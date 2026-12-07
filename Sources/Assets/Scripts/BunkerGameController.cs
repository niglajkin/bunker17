using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bunker17
{
    /// <summary>Owns game flow and rules. All visual presentation lives in BunkerGameView.</summary>
    public sealed class BunkerGameController : MonoBehaviour
    {
        [SerializeField] private BunkerGameView view;
        [SerializeField] private BunkerAudioController audioController;

        private GameState state = new GameState();
        private readonly List<int> eventDeck = new List<int>();
        private BunkerEvent currentEvent;
        private int selectedChoice = -1;
        private bool gameRunning;
        private bool resolving;
        private bool pendingEnding;

        public void Configure(BunkerGameView gameView, BunkerAudioController bunkerAudio)
        {
            view = gameView;
            audioController = bunkerAudio;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            view.Bind(this);
            audioController.Begin();
            RefreshAll();
            ShowMainMenu();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.mKey.wasPressedThisFrame)
                audioController.ToggleMute();

            if (gameRunning && !view.IsModalOpen && keyboard.escapeKey.wasPressedThisFrame)
                TogglePause();
        }

        public void NewGame()
        {
            Time.timeScale = 1f;
            state = new GameState();
            eventDeck.Clear();
            for (int id = 2; id <= 10; id++)
                eventDeck.Add(id);
            System.Random random = new System.Random(Environment.TickCount);
            for (int i = eventDeck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (eventDeck[i], eventDeck[j]) = (eventDeck[j], eventDeck[i]);
            }
            gameRunning = true;
            resolving = false;
            pendingEnding = false;
            view.HideAllOverlays();
            BeginDay();
        }

        private void BeginDay()
        {
            state.PowerSavingTonight = false;
            state.IllnessStabilizedTonight = false;
            selectedChoice = -1;
            resolving = false;
            int eventId;
            if (state.Day == 1) eventId = 1;
            else if (state.Day >= 7) eventId = 12;
            else if (state.Day == 6 && !state.RadioWorking) eventId = 8;
            else if (state.IllnessActive) eventId = 3;
            else if (eventDeck.Count > 0)
            {
                eventId = eventDeck[0];
                eventDeck.RemoveAt(0);
            }
            else eventId = 11;
            currentEvent = GameContent.CreateEvent(eventId, state);
            state.LastLog = $"Day {state.Day}: {currentEvent.Title}. Select one action, then end the day.";
            audioController.PlayEventCue(eventId);
            RefreshAll();
        }

        public void SelectChoice(int index)
        {
            if (currentEvent == null || index < 0 || index >= currentEvent.Choices.Count) return;
            EventChoice choice = currentEvent.Choices[index];
            if (!choice.IsAvailable(state))
            {
                audioController.PlayNegative();
                return;
            }
            selectedChoice = index;
            RefreshAll();
        }

        public void ResolveDay()
        {
            if (resolving || selectedChoice < 0 || currentEvent == null) return;
            EventChoice choice = currentEvent.Choices[selectedChoice];
            if (!choice.IsAvailable(state))
            {
                selectedChoice = -1;
                audioController.PlayNegative();
                RefreshAll();
                return;
            }
            resolving = true;
            int survivorsBefore = state.Survivors;
            List<string> log = new List<string> { $"ACTION — {choice.Title}" };
            choice.Apply(state, log);
            ClampResources();
            ResolveFood(log);
            ResolveEnergy(log);
            ResolveIllness(log);
            ClampResources();
            state.LastLog = string.Join("\n", log);
            pendingEnding = state.Survivors <= 0 || state.Day >= 7;
            audioController.PlayEndDay();
            if (state.Survivors < survivorsBefore) audioController.PlayNegative();
            else audioController.PlayPositive();
            RefreshAll();
            view.ShowSummary($"DAY {state.Day} COMPLETE",
                state.LastLog + $"\n\nSURVIVORS {state.Survivors}   FOOD {state.Food}   ENERGY {state.Energy}   MEDICINE {state.Medicine}", pendingEnding);
        }

        private void ResolveFood(List<string> log)
        {
            int cost = state.NightlyFoodCost;
            if (state.Food >= cost)
            {
                state.Food -= cost;
                state.ConsecutiveFoodShortages = 0;
                log.Add($"NIGHT — The group consumed {cost} food.");
                return;
            }
            int consumed = state.Food;
            state.Food = 0;
            state.ConsecutiveFoodShortages++;
            log.Add($"NIGHT — Food shortage: only {consumed} of {cost} food was available.");
            if (state.ConsecutiveFoodShortages >= 2 && state.Survivors > 0)
            {
                state.Survivors--;
                state.ConsecutiveFoodShortages = 0;
                log.Add("LOSS — Two consecutive food shortages cost one survivor.");
            }
        }

        private void ResolveEnergy(List<string> log)
        {
            int cost = state.NightlyEnergyCost;
            if (cost == 0)
            {
                state.BlackoutLastNight = false;
                log.Add("NIGHT — Power-saving mode used no energy; the infirmary was offline.");
                return;
            }
            if (state.Energy >= cost)
            {
                state.Energy -= cost;
                state.BlackoutLastNight = false;
                log.Add($"NIGHT — The shelter consumed {cost} energy.");
                return;
            }
            int consumed = state.Energy;
            state.Energy = 0;
            state.BlackoutLastNight = true;
            log.Add($"BLACKOUT — The shelter had only {consumed} of {cost} required energy.");
        }

        private void ResolveIllness(List<string> log)
        {
            if (!state.IllnessActive) return;
            if (state.IllnessStabilizedTonight)
            {
                state.UntreatedIllnessNights = 0;
                log.Add("HEALTH — Bed rest stabilized the illness for tonight.");
                return;
            }
            state.UntreatedIllnessNights++;
            log.Add($"HEALTH — Illness remained untreated ({state.UntreatedIllnessNights}/2 nights).");
            if (state.UntreatedIllnessNights >= 2 && state.Survivors > 0)
            {
                state.Survivors--;
                state.IllnessActive = false;
                state.UntreatedIllnessNights = 0;
                log.Add("LOSS — The untreated illness cost one survivor.");
            }
        }

        public void ContinueAfterSummary()
        {
            view.HideSummary();
            if (pendingEnding) { ShowEnding(); return; }
            state.Day++;
            BeginDay();
        }

        private void ShowEnding()
        {
            gameRunning = false;
            if (state.CoordinatesSent && state.Survivors == 6)
            {
                audioController.PlayPositive();
                view.ShowEnding("FULL EVACUATION", "The coordinates reached the rescue aircraft.\n\nAll six survivors leave Bunker 17 together.\n\nThe shelter held.", true);
            }
            else if (state.CoordinatesSent && state.Survivors > 0)
            {
                audioController.PlayPositive();
                view.ShowEnding("PARTIAL EVACUATION", $"The coordinates reached the rescue aircraft.\n\n{state.Survivors} survivor{(state.Survivors == 1 ? "" : "s")} leave Bunker 17.\n\nNot everyone made it to the seventh day.", true);
            }
            else
            {
                audioController.PlayNegative();
                string body = state.Survivors <= 0 ? "No one remained alive to meet the evacuation team.\n\nBunker 17 fell silent." : "The evacuation aircraft never received usable coordinates.\n\nThe remaining survivors are left beneath the surface.";
                view.ShowEnding("RESCUE FAILED", body, false);
            }
        }

        public void TogglePause()
        {
            bool paused = !view.IsPaused;
            view.SetPaused(paused);
            Time.timeScale = paused ? 0f : 1f;
        }

        public void ShowMainMenu()
        {
            Time.timeScale = 1f;
            gameRunning = false;
            resolving = false;
            view.ShowMainMenu();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ClampResources()
        {
            state.Survivors = Mathf.Clamp(state.Survivors, 0, 6);
            state.Food = Mathf.Max(0, state.Food);
            state.Energy = Mathf.Max(0, state.Energy);
            state.Medicine = Mathf.Max(0, state.Medicine);
        }

        private void RefreshAll() => view.Render(state, currentEvent, selectedChoice, resolving);
    }
}

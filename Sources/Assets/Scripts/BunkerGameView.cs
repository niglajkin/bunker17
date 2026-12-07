using System;
using UnityEngine;
using UnityEngine.UI;

namespace Bunker17
{
    /// <summary>Scene-authored presentation. Runtime code only changes dynamic state.</summary>
    public sealed class BunkerGameView : MonoBehaviour
    {
        [Serializable]
        public sealed class RoomBinding
        {
            public RawImage Prop;
            public Image Focus;
            public Text Status;
        }

        [Serializable]
        public sealed class SceneBindings
        {
            public Text Day;
            public Text Survivors;
            public Text Food;
            public Text Energy;
            public Text Medicine;
            public Image[] SurvivorTokens;
            public Text EventTitle;
            public Text ShelterLog;
            public Button[] ChoiceButtons;
            public Text[] ChoiceLabels;
            public Button EndDayButton;
            public Text EndDayLabel;
            public RoomBinding[] Rooms;
            public Image Blackout;

            public Texture2D GeneratorWorking;
            public Texture2D GeneratorFaulty;
            public Texture2D InfirmaryReady;
            public Texture2D InfirmaryEmergency;
            public Texture2D StorageStocked;
            public Texture2D StorageDamaged;
            public Texture2D RadioWorking;
            public Texture2D RadioBroken;
            public Texture2D RadioTransmitting;

            public GameObject MainMenu;
            public Button NewGameButton;
            public Button QuitButton;
            public GameObject Pause;
            public Button ResumeButton;
            public Button RestartButton;
            public Button PauseMenuButton;
            public GameObject Summary;
            public Text SummaryTitle;
            public Text SummaryBody;
            public Button SummaryContinueButton;
            public Text SummaryContinueLabel;
            public GameObject Ending;
            public Text EndingTitle;
            public Text EndingBody;
            public Button EndingRestartButton;
            public Button EndingMenuButton;
        }

        private static readonly Color TextMain = Hex("E8E3D6");
        private static readonly Color TextMuted = Hex("AEB5C3");
        private static readonly Color Accent = Hex("F2A33A");
        private static readonly Color Danger = Hex("E0524D");
        private static readonly Color Safe = Hex("6FC08A");

        [SerializeField] private SceneBindings bindings;
        private readonly bool[] focusedRooms = new bool[4];
        private float pulseTime;

        public bool IsPaused => bindings.Pause.activeSelf;
        public bool IsModalOpen => bindings.MainMenu.activeSelf || bindings.Summary.activeSelf || bindings.Ending.activeSelf;

        public void Configure(SceneBindings sceneBindings) => bindings = sceneBindings;

        public void Bind(BunkerGameController controller)
        {
            for (int i = 0; i < bindings.ChoiceButtons.Length; i++)
            {
                int choiceIndex = i;
                bindings.ChoiceButtons[i].onClick.AddListener(() => controller.SelectChoice(choiceIndex));
            }
            bindings.EndDayButton.onClick.AddListener(controller.ResolveDay);
            bindings.NewGameButton.onClick.AddListener(controller.NewGame);
            bindings.QuitButton.onClick.AddListener(controller.QuitGame);
            bindings.ResumeButton.onClick.AddListener(controller.TogglePause);
            bindings.RestartButton.onClick.AddListener(controller.NewGame);
            bindings.PauseMenuButton.onClick.AddListener(controller.ShowMainMenu);
            bindings.SummaryContinueButton.onClick.AddListener(controller.ContinueAfterSummary);
            bindings.EndingRestartButton.onClick.AddListener(controller.NewGame);
            bindings.EndingMenuButton.onClick.AddListener(controller.ShowMainMenu);
        }

        private void Update()
        {
            pulseTime += Time.unscaledDeltaTime;
            float alpha = 0.12f + (Mathf.Sin(pulseTime * 3.4f) + 1f) * 0.055f;
            for (int i = 0; i < bindings.Rooms.Length; i++)
                bindings.Rooms[i].Focus.color = focusedRooms[i] ? new Color(1f, 0.38f, 0.08f, alpha) : Color.clear;
        }

        public void Render(GameState state, BunkerEvent currentEvent, int selectedChoice, bool resolving)
        {
            bindings.Day.text = $"DAY {state.Day} / 7";
            bindings.Survivors.text = $"SURVIVORS {state.Survivors}";
            bindings.Food.text = $"FOOD {state.Food}";
            bindings.Energy.text = $"ENERGY {state.Energy}";
            bindings.Medicine.text = $"MEDICINE {state.Medicine}";
            for (int i = 0; i < bindings.SurvivorTokens.Length; i++)
                bindings.SurvivorTokens[i].gameObject.SetActive(i < state.Survivors);

            if (currentEvent != null)
            {
                bindings.EventTitle.text = currentEvent.Title;
                bindings.ShelterLog.text = currentEvent.Description + "\n<color=#F2A33A>" + state.LastLog + "</color>";
            }
            else
            {
                bindings.EventTitle.text = "SHELTER STANDBY";
                bindings.ShelterLog.text = state.LastLog;
            }

            RenderChoices(state, currentEvent, selectedChoice, resolving);
            RenderRooms(state, currentEvent);
        }

        private void RenderChoices(GameState state, BunkerEvent currentEvent, int selectedChoice, bool resolving)
        {
            for (int i = 0; i < bindings.ChoiceButtons.Length; i++)
            {
                bool exists = currentEvent != null && i < currentEvent.Choices.Count;
                bindings.ChoiceButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                EventChoice choice = currentEvent.Choices[i];
                bool available = choice.IsAvailable(state);
                bindings.ChoiceButtons[i].interactable = available;
                bindings.ChoiceLabels[i].text = available
                    ? $"{choice.Title.ToUpperInvariant()}\n<size=14><color=#AEB5C3>{choice.Description}</color></size>"
                    : $"{choice.Title.ToUpperInvariant()}\n<size=14><color=#E0524D>{choice.Requirement}</color></size>";
                bindings.ChoiceButtons[i].image.color = selectedChoice == i ? Safe : (available ? Color.white : new Color(0.38f, 0.40f, 0.46f, 0.72f));
            }
            bool canEnd = selectedChoice >= 0 && currentEvent != null && currentEvent.Choices[selectedChoice].IsAvailable(state) && !resolving;
            bindings.EndDayButton.interactable = canEnd;
            bindings.EndDayButton.image.color = canEnd ? Color.white : new Color(0.38f, 0.40f, 0.46f, 0.82f);
            bindings.EndDayLabel.text = canEnd ? "END DAY" : "SELECT AN ACTION";
        }

        private void RenderRooms(GameState state, BunkerEvent currentEvent)
        {
            int eventId = currentEvent?.Id ?? 0;
            bindings.Rooms[0].Prop.texture = state.GeneratorWorking && eventId != 1 && eventId != 7 ? bindings.GeneratorWorking : bindings.GeneratorFaulty;
            bindings.Rooms[1].Prop.texture = state.IllnessActive || eventId == 3 || eventId == 10 ? bindings.InfirmaryEmergency : bindings.InfirmaryReady;
            bindings.Rooms[2].Prop.texture = eventId == 2 || eventId == 4 ? bindings.StorageDamaged : bindings.StorageStocked;
            bindings.Rooms[3].Prop.texture = eventId == 12 ? bindings.RadioTransmitting : (!state.RadioWorking || eventId == 8 ? bindings.RadioBroken : bindings.RadioWorking);

            bindings.Rooms[0].Status.text = state.GeneratorWorking ? "GENERATOR · ONLINE" : "GENERATOR · FAULT";
            bindings.Rooms[1].Status.text = state.IllnessActive ? $"INFIRMARY · FEVER {state.UntreatedIllnessNights}/2" : (state.InfirmaryPowered ? "INFIRMARY · READY" : "INFIRMARY · OFFLINE");
            bindings.Rooms[2].Status.text = state.Food <= Mathf.Max(2, state.NightlyFoodCost * 2) ? "STORAGE · LOW" : "STORAGE · STOCKED";
            bindings.Rooms[3].Status.text = state.RadioWorking ? (eventId == 12 ? "RADIO · TRANSMITTING" : "RADIO · READY") : "RADIO · DAMAGED";

            Array.Clear(focusedRooms, 0, focusedRooms.Length);
            if (eventId == 1 || eventId == 7) focusedRooms[0] = true;
            else if (eventId == 3 || eventId == 10) focusedRooms[1] = true;
            else if (eventId == 2 || eventId == 4 || eventId == 6) focusedRooms[2] = true;
            else if (eventId == 5 || eventId == 8 || eventId == 12) focusedRooms[3] = true;
            else if (eventId == 9) for (int i = 0; i < focusedRooms.Length; i++) focusedRooms[i] = true;
            else if (eventId == 11) focusedRooms[state.GeneratorWorking ? 2 : 0] = true;

            bindings.Blackout.gameObject.SetActive(state.BlackoutLastNight);
        }

        public void HideAllOverlays()
        {
            bindings.MainMenu.SetActive(false);
            bindings.Pause.SetActive(false);
            bindings.Summary.SetActive(false);
            bindings.Ending.SetActive(false);
        }

        public void ShowMainMenu()
        {
            HideAllOverlays();
            bindings.MainMenu.SetActive(true);
        }

        public void SetPaused(bool paused)
        {
            bindings.Pause.SetActive(paused);
        }

        public void ShowSummary(string title, string body, bool finalDay)
        {
            bindings.SummaryTitle.text = title;
            bindings.SummaryBody.text = body;
            bindings.SummaryContinueLabel.text = finalDay ? "SEE OUTCOME" : "CONTINUE";
            bindings.Summary.SetActive(true);
        }

        public void HideSummary() => bindings.Summary.SetActive(false);

        public void ShowEnding(string title, string body, bool success)
        {
            bindings.EndingTitle.text = title;
            bindings.EndingTitle.color = success ? Accent : Danger;
            bindings.EndingBody.text = body;
            bindings.Ending.SetActive(true);
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}

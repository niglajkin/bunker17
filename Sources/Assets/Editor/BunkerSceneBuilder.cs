using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bunker17.Editor
{
    /// <summary>Creates the authored game scene in edit mode. No layout is generated at runtime.</summary>
    public static class BunkerSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/BunkerGame.unity";
        private static Font fontBody;
        private static Font fontDisplay;
        private static Sprite logPanelSprite;
        private static Sprite buttonNormalSprite;
        private static Sprite roomFrameSprite;

        private static readonly Color Background = Hex("080B12");
        private static readonly Color TextMain = Hex("E8E3D6");
        private static readonly Color TextMuted = Hex("AEB5C3");
        private static readonly Color Accent = Hex("F2A33A");

        [MenuItem("Bunker 17/Rebuild Authored Scene")]
        public static void RebuildScene()
        {
            ConfigureImports();
            fontBody = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Rajdhani-Medium.ttf");
            fontDisplay = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Quantico-Bold.ttf");
            if (fontBody == null || fontDisplay == null)
                throw new InvalidOperationException("Bunker 17 fonts are missing from Assets/Fonts.");
            logPanelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/log_panel.png");
            buttonNormalSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/button_normal_v3.png");
            roomFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/room_frame.png");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();
            BunkerAudioController audio = CreateAudio();

            GameObject gameRoot = new GameObject("Bunker 17 - Game");
            BunkerGameView view = gameRoot.AddComponent<BunkerGameView>();
            BunkerGameController controller = gameRoot.AddComponent<BunkerGameController>();
            BunkerGameView.SceneBindings bindings = BuildCanvas(gameRoot.transform);
            view.Configure(bindings);
            controller.Configure(view, audio);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = gameRoot;
            Debug.Log("Bunker 17 authored scene rebuilt: " + ScenePath);
        }

        private static BunkerGameView.SceneBindings BuildCanvas(Transform parent)
        {
            BunkerGameView.SceneBindings b = new BunkerGameView.SceneBindings();
            GameObject canvasObject = new GameObject("Bunker 17 UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            CreateImage("Backdrop", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, Background);

            RectTransform header = CreateRect("Plain Resource Header", canvasObject.transform, new Vector2(.02f, .90f), new Vector2(.98f, .985f));
            CreateImage("Header Shade", header, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(.015f, .025f, .055f, .78f));
            CreateImage("Copper Divider", header, new Vector2(0f, 0f), new Vector2(1f, .035f), Vector2.zero, Vector2.zero, null, Hex("A85D30"));
            CreateText("Title", header, new Vector2(.012f, .08f), new Vector2(.22f, .96f), "BUNKER 17", 34, FontStyle.Bold, TextAnchor.MiddleLeft, TextMain);
            b.Day = CreateText("Day", header, new Vector2(.22f, .08f), new Vector2(.36f, .96f), "DAY 1 / 7", 25, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            RectTransform survivorGroup = CreateRect("Survivor Group", header, new Vector2(.36f, .02f), new Vector2(.54f, .98f));
            b.Survivors = CreateText("Survivor Count", survivorGroup, new Vector2(0f, .52f), new Vector2(1f, 1f), "SURVIVORS 6", 20, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            b.SurvivorTokens = new Image[6];
            Sprite survivorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/survivor.png");
            for (int i = 0; i < 6; i++)
            {
                float x = .06f + i * .158f;
                b.SurvivorTokens[i] = CreateImage("Survivor " + (i + 1), survivorGroup, new Vector2(x, .05f), new Vector2(x + .15f, .50f), Vector2.zero, Vector2.zero, survivorSprite, Color.white);
                b.SurvivorTokens[i].preserveAspect = true;
            }
            b.Food = CreateText("Food", header, new Vector2(.54f, .08f), new Vector2(.69f, .96f), "FOOD 18", 24, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            b.Energy = CreateText("Energy", header, new Vector2(.69f, .08f), new Vector2(.85f, .96f), "ENERGY 12", 24, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            b.Medicine = CreateText("Medicine", header, new Vector2(.85f, .08f), new Vector2(.995f, .96f), "MEDICINE 2", 23, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);

            RectTransform roomsRoot = CreateRect("Shelter Rooms", canvasObject.transform, new Vector2(.015f, .17f), new Vector2(.675f, .90f));
            b.Rooms = new BunkerGameView.RoomBinding[4];
            b.Rooms[0] = CreateRoom(roomsRoot, "Generator Room", new Vector2(0f, .5f), new Vector2(.5f, 1f), Texture("Assets/Art/Rooms/room_generator_shell.png"), Texture("Assets/Art/Props/generator_working.png"), new Vector2(.05f, .12f), new Vector2(.95f, .68f));
            b.Rooms[1] = CreateRoom(roomsRoot, "Infirmary", new Vector2(.5f, .5f), new Vector2(1f, 1f), Texture("Assets/Art/Rooms/room_infirmary_shell.png"), Texture("Assets/Art/Props/infirmary_ready.png"), new Vector2(.06f, .10f), new Vector2(.94f, .72f));
            b.Rooms[2] = CreateRoom(roomsRoot, "Storage", new Vector2(0f, 0f), new Vector2(.5f, .5f), Texture("Assets/Art/Rooms/room_storage_shell.png"), Texture("Assets/Art/Props/storage_stocked.png"), new Vector2(.04f, .06f), new Vector2(.96f, .78f));
            b.Rooms[3] = CreateRoom(roomsRoot, "Airlock and Radio", new Vector2(.5f, 0f), new Vector2(1f, .5f), Texture("Assets/Art/Rooms/room_airlock_shell.png"), Texture("Assets/Art/Props/radio_working.png"), new Vector2(.34f, .08f), new Vector2(.98f, .72f));
            b.Blackout = CreateImage("Blackout", roomsRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(0f, 0.03f, .08f, .72f));
            b.Blackout.raycastTarget = false;

            RectTransform eventPanel = CreateBunkerPanel("Event Panel", canvasObject.transform, new Vector2(.685f, .17f), new Vector2(.985f, .90f));
            RectTransform eventContent = CreateRect("Padded Event Content", eventPanel, new Vector2(.095f, .13f), new Vector2(.905f, .84f));
            b.EventTitle = CreateFittedText("Event Title", eventContent, new Vector2(0f, .75f), new Vector2(1f, .98f), "SHELTER STANDBY", 27, 18, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            b.ChoiceButtons = new Button[3];
            b.ChoiceLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float top = .68f - i * .19f;
                b.ChoiceButtons[i] = CreateButton("Choice " + (i + 1), eventContent, new Vector2(0f, top - .15f), new Vector2(1f, top), "CHOICE", 19);
                b.ChoiceLabels[i] = b.ChoiceButtons[i].GetComponentInChildren<Text>();
                b.ChoiceLabels[i].resizeTextForBestFit = true;
                b.ChoiceLabels[i].resizeTextMinSize = 14;
                b.ChoiceLabels[i].resizeTextMaxSize = 19;
                b.ChoiceLabels[i].lineSpacing = .88f;
            }
            RectTransform logPanel = CreateSkinnedPanel("Shelter Log", canvasObject.transform, new Vector2(.015f, .025f), new Vector2(.675f, .16f), logPanelSprite, Hex("090E1C"));
            CreateText("Log Label", logPanel, new Vector2(.025f, .70f), new Vector2(.25f, .94f), "INCIDENT LOG", 16, FontStyle.Bold, TextAnchor.MiddleLeft, Accent);
            b.ShelterLog = CreateFittedText("Log", logPanel, new Vector2(.025f, .08f), new Vector2(.975f, .72f), "The shelter is waiting.", 17, 13, FontStyle.Normal, TextAnchor.UpperLeft, TextMain);
            b.EndDayButton = CreateButton("End Day", canvasObject.transform, new Vector2(.685f, .025f), new Vector2(.985f, .16f), "SELECT AN ACTION", 27);
            b.EndDayLabel = b.EndDayButton.GetComponentInChildren<Text>();

            BuildOverlays(canvasObject.transform, b);
            b.GeneratorWorking = Texture("Assets/Art/Props/generator_working.png");
            b.GeneratorFaulty = Texture("Assets/Art/Props/generator_faulty.png");
            b.InfirmaryReady = Texture("Assets/Art/Props/infirmary_ready.png");
            b.InfirmaryEmergency = Texture("Assets/Art/Props/infirmary_emergency.png");
            b.StorageStocked = Texture("Assets/Art/Props/storage_stocked.png");
            b.StorageDamaged = Texture("Assets/Art/Props/storage_damaged.png");
            b.RadioWorking = Texture("Assets/Art/Props/radio_working.png");
            b.RadioBroken = Texture("Assets/Art/Props/radio_broken.png");
            b.RadioTransmitting = Texture("Assets/Art/Props/radio_transmitting.png");
            return b;
        }

        private static BunkerGameView.RoomBinding CreateRoom(Transform parent, string name, Vector2 min, Vector2 max, Texture2D shell, Texture2D prop, Vector2 propMin, Vector2 propMax)
        {
            RectTransform root = CreateRect(name, parent, min, max, new Vector2(2, 2), new Vector2(-2, -2));
            CreateRaw("Room Shell", root, Vector2.zero, Vector2.one, shell);
            RawImage propImage = CreateRaw("Placed Equipment", root, propMin, propMax, prop);
            RectTransform clippedEffects = CreateRect("Clipped Room Effects", root, new Vector2(.035f, .065f), new Vector2(.965f, .935f));
            clippedEffects.gameObject.AddComponent<RectMask2D>();
            Image focus = CreateImage("Incident Lighting", clippedEffects, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, Color.clear);
            focus.raycastTarget = false;
            Image frame = CreateImage("Steel Room Frame", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, roomFrameSprite, Color.white);
            frame.preserveAspect = false;
            RectTransform statusBack = CreateImage("Status Plate", root, new Vector2(.025f, .86f), new Vector2(.56f, .975f), Vector2.zero, Vector2.zero, null, new Color(.025f, .035f, .065f, .90f)).rectTransform;
            Text status = CreateText("Status", statusBack, new Vector2(.035f, .05f), new Vector2(.965f, .95f), name.ToUpperInvariant(), 15, FontStyle.Bold, TextAnchor.MiddleLeft, TextMain);
            return new BunkerGameView.RoomBinding { Prop = propImage, Focus = focus, Status = status };
        }

        private static void BuildOverlays(Transform canvas, BunkerGameView.SceneBindings b)
        {
            b.MainMenu = CreateOverlay("Main Menu", canvas);
            RectTransform menu = CreateModalWindow("Menu Card", b.MainMenu.transform, new Vector2(.285f, .12f), new Vector2(.715f, .88f));
            CreateFittedText("Menu Title", menu, new Vector2(.09f, .785f), new Vector2(.91f, .91f), "BUNKER 17", 44, 32, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            CreateFittedText("Subtitle", menu, new Vector2(.10f, .69f), new Vector2(.90f, .77f), "SEVEN DAYS BELOW", 21, 16, FontStyle.Bold, TextAnchor.MiddleCenter, Accent);
            CreateFittedText("Premise", menu, new Vector2(.13f, .47f), new Vector2(.87f, .65f), "Keep six survivors alive, stabilize the shelter, and transmit the coordinates before the evacuation window closes.", 23, 18, FontStyle.Normal, TextAnchor.MiddleCenter, TextMuted);
            b.NewGameButton = CreateButton("New Game", menu, new Vector2(.18f, .30f), new Vector2(.82f, .415f), "NEW GAME", 21);
            b.QuitButton = CreateButton("Quit", menu, new Vector2(.18f, .165f), new Vector2(.82f, .275f), "QUIT", 19);
            CreateFittedText("Controls", menu, new Vector2(.20f, .075f), new Vector2(.80f, .13f), "ESC PAUSE  ·  M MUTE", 13, 10, FontStyle.Normal, TextAnchor.MiddleCenter, TextMuted);

            b.Pause = CreateOverlay("Pause", canvas);
            RectTransform pause = CreateModalWindow("Pause Card", b.Pause.transform, new Vector2(.345f, .22f), new Vector2(.655f, .78f));
            CreateFittedText("Pause Title", pause, new Vector2(.10f, .76f), new Vector2(.90f, .90f), "PAUSED", 36, 28, FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            b.ResumeButton = CreateButton("Resume", pause, new Vector2(.15f, .54f), new Vector2(.85f, .66f), "RESUME", 20);
            b.RestartButton = CreateButton("Restart", pause, new Vector2(.15f, .36f), new Vector2(.85f, .48f), "RESTART", 20);
            b.PauseMenuButton = CreateButton("Main Menu", pause, new Vector2(.15f, .18f), new Vector2(.85f, .30f), "MAIN MENU", 20);

            b.Summary = CreateOverlay("Daily Summary", canvas);
            RectTransform summary = CreateModalWindow("Summary Card", b.Summary.transform, new Vector2(.22f, .13f), new Vector2(.78f, .87f));
            b.SummaryTitle = CreateFittedText("Summary Title", summary, new Vector2(.08f, .79f), new Vector2(.92f, .91f), "DAY COMPLETE", 32, 24, FontStyle.Bold, TextAnchor.MiddleCenter, Accent);
            b.SummaryBody = CreateFittedText("Summary Body", summary, new Vector2(.11f, .26f), new Vector2(.89f, .76f), "", 23, 17, FontStyle.Normal, TextAnchor.UpperLeft, TextMain);
            b.SummaryContinueButton = CreateButton("Continue", summary, new Vector2(.27f, .09f), new Vector2(.73f, .205f), "CONTINUE", 20);
            b.SummaryContinueLabel = b.SummaryContinueButton.GetComponentInChildren<Text>();

            b.Ending = CreateOverlay("Ending", canvas);
            RectTransform ending = CreateModalWindow("Ending Card", b.Ending.transform, new Vector2(.22f, .14f), new Vector2(.78f, .86f));
            b.EndingTitle = CreateFittedText("Ending Title", ending, new Vector2(.08f, .75f), new Vector2(.92f, .90f), "ENDING", 36, 26, FontStyle.Bold, TextAnchor.MiddleCenter, Accent);
            b.EndingBody = CreateFittedText("Ending Body", ending, new Vector2(.12f, .36f), new Vector2(.88f, .70f), "", 26, 20, FontStyle.Normal, TextAnchor.MiddleCenter, TextMain);
            b.EndingRestartButton = CreateButton("Play Again", ending, new Vector2(.10f, .13f), new Vector2(.47f, .255f), "PLAY AGAIN", 19);
            b.EndingMenuButton = CreateButton("Ending Menu", ending, new Vector2(.53f, .13f), new Vector2(.90f, .255f), "MAIN MENU", 19);
        }

        private static GameObject CreateOverlay(string name, Transform parent)
        {
            Image overlay = CreateImage(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(0f, .01f, .03f, .84f));
            overlay.raycastTarget = true;
            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private static RectTransform CreateModalWindow(string name, Transform parent, Vector2 min, Vector2 max)
        {
            RectTransform panel = CreateBunkerPanel(name, parent, min, max);
            return CreateRect("Padded Modal Content", panel, new Vector2(.085f, .085f), new Vector2(.915f, .915f));
        }

        private static RectTransform CreateBunkerPanel(string name, Transform parent, Vector2 min, Vector2 max)
        {
            RectTransform root = CreateRect(name, parent, min, max);
            Image backing = CreateImage("Inset Opaque Backing", root, new Vector2(.028f, .045f), new Vector2(.972f, .955f), Vector2.zero, Vector2.zero, null, Hex("050914"));
            backing.raycastTarget = false;
            Image frame = CreateImage("Room-Matched Steel Frame", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, roomFrameSprite, Color.white);
            frame.type = Image.Type.Sliced;
            frame.fillCenter = true;
            frame.raycastTarget = false;
            return root;
        }

        private static RectTransform CreateSkinnedPanel(string name, Transform parent, Vector2 min, Vector2 max, Sprite sprite, Color opaqueFill)
        {
            RectTransform root = CreateRect(name, parent, min, max);
            Image backing = root.gameObject.AddComponent<Image>();
            backing.color = opaqueFill;
            backing.raycastTarget = false;

            Image skin = CreateImage("Pixel Art Skin", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sprite, Color.white);
            skin.type = Image.Type.Sliced;
            skin.raycastTarget = false;
            return root;
        }

        private static Button CreateButton(string name, Transform parent, Vector2 min, Vector2 max, string label, int size)
        {
            Image image = CreateImage(name, parent, min, max, Vector2.zero, Vector2.zero, buttonNormalSprite, Color.white);
            image.type = Image.Type.Simple;
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex("D58B61");
            colors.selectedColor = Color.white;
            colors.pressedColor = Hex("A95732");
            colors.disabledColor = new Color(.38f, .40f, .46f, .78f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = .08f;
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            Text buttonLabel = CreateFittedText("Label", image.transform, new Vector2(.08f, .15f), new Vector2(.92f, .85f), label, size, Mathf.Max(13, size - 5), FontStyle.Bold, TextAnchor.MiddleCenter, TextMain);
            buttonLabel.raycastTarget = false;
            return button;
        }

        private static Text CreateFittedText(string name, Transform parent, Vector2 min, Vector2 max, string value, int maxSize, int minSize, FontStyle style, TextAnchor anchor, Color color)
        {
            Text text = CreateText(name, parent, min, max, value, maxSize, style, anchor, color);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = maxSize;
            return text;
        }

        private static Text CreateText(string name, Transform parent, Vector2 min, Vector2 max, string value, int size, FontStyle style, TextAnchor anchor, Color color)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = style == FontStyle.Bold ? fontDisplay : fontBody;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style == FontStyle.Bold ? FontStyle.Normal : style;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.lineSpacing = .94f;
            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .75f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        private static RawImage CreateRaw(string name, Transform parent, Vector2 min, Vector2 max, Texture2D texture)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
            RawImage raw = rect.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = Color.white;
            raw.raycastTarget = false;
            return raw;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, Sprite sprite, Color color)
        {
            RectTransform rect = CreateRect(name, parent, min, max, offsetMin, offsetMax);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 min, Vector2 max, Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin ?? Vector2.zero;
            rect.offsetMax = offsetMax ?? Vector2.zero;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.orthographic = true;
            cameraObject.tag = "MainCamera";
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystemObject.GetComponent<EventSystem>().sendNavigationEvents = false;
        }

        private static BunkerAudioController CreateAudio()
        {
            GameObject root = new GameObject("Bunker Audio");
            AudioSource music = root.AddComponent<AudioSource>();
            AudioSource effects = root.AddComponent<AudioSource>();
            music.playOnAwake = false;
            effects.playOnAwake = false;
            BunkerAudioController audio = root.AddComponent<BunkerAudioController>();
            audio.Configure(music, effects,
                Clip("Assets/Audio/bunker_ambience.wav"),
                new AudioClip[] {
                    null,
                    Clip("Assets/Audio/Incidents/incident_01_generator_stalls.wav"),
                    Clip("Assets/Audio/Incidents/incident_02_spoiled_rations.wav"),
                    Clip("Assets/Audio/Incidents/incident_03_fever.wav"),
                    Clip("Assets/Audio/Incidents/incident_04_shelf_collapse.wav"),
                    Clip("Assets/Audio/Incidents/incident_05_airlock_noise.wav"),
                    Clip("Assets/Audio/Incidents/incident_06_crate_signal.wav"),
                    Clip("Assets/Audio/Incidents/incident_07_ventilation.wav"),
                    Clip("Assets/Audio/Incidents/incident_08_radio_wiring.wav"),
                    Clip("Assets/Audio/Incidents/incident_09_exhaustion.wav"),
                    Clip("Assets/Audio/Incidents/incident_10_medicine_leak.wav"),
                    Clip("Assets/Audio/Incidents/incident_11_maintenance.wav"),
                    Clip("Assets/Audio/Incidents/incident_12_final_transmission.wav")
                },
                Clip("Assets/Audio/end_day.wav"),
                new[] { Clip("Assets/Audio/resource_positive.wav"), Clip("Assets/Audio/resource_positive_2.wav") },
                new[] { Clip("Assets/Audio/resource_negative.wav"), Clip("Assets/Audio/resource_negative_2.wav") });
            return audio;
        }

        private static Texture2D Texture(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        private static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static void ConfigureImports()
        {
            string[] textures = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Rooms", "Assets/Art/Props", "Assets/Art/UI" });
            foreach (string guid in textures)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 4096;
                importer.alphaIsTransparency = true;
                if (path.StartsWith("Assets/Art/UI/", StringComparison.Ordinal))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    if (path.EndsWith("panel.png")) importer.spriteBorder = new Vector4(95, 95, 95, 95);
                    else if (path.EndsWith("button.png")) importer.spriteBorder = new Vector4(180, 180, 180, 180);
                    else if (path.EndsWith("hud_header.png")) importer.spriteBorder = new Vector4(120, 58, 120, 58);
                    else if (path.EndsWith("event_console.png")) importer.spriteBorder = new Vector4(85, 105, 85, 145);
                    else if (path.EndsWith("log_panel.png")) importer.spriteBorder = new Vector4(90, 90, 90, 90);
                    else if (path.EndsWith("modal_window.png")) importer.spriteBorder = new Vector4(145, 125, 145, 145);
                    else if (path.EndsWith("hud_header_v3.png")) importer.spriteBorder = new Vector4(80, 24, 80, 24);
                    else if (path.EndsWith("modal_window_v3.png")) importer.spriteBorder = new Vector4(78, 78, 78, 78);
                    else if (path.EndsWith("room_frame.png")) importer.spriteBorder = new Vector4(108, 120, 108, 132);
                    else if (path.EndsWith("button_normal_v3.png") || path.EndsWith("button_hover_v3.png") || path.EndsWith("button_pressed_v3.png"))
                        importer.spriteBorder = new Vector4(145, 40, 145, 40);
                }
                else importer.textureType = TextureImporterType.Default;
                importer.SaveAndReimport();
            }
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}

using SlotGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SlotGame.EditorTools
{
    /// <summary>Creates the complete game scene from one menu command.</summary>
    public static class SlotSceneBuilder
    {
        private const string Art = "Assets/SlotMachine/Art/";
        private const string ScenePath = "Assets/SlotMachine/Scenes/SlotMachine.unity";

        [MenuItem("Slot Machine/Build Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ImportSprites();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().orthographic = true;
            camera.GetComponent<Camera>().backgroundColor = Color.black;
            CreateEventSystem();

            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Transform canvas = canvasObject.transform;

            Picture("Background", canvas, "background", Vector2.zero, new Vector2(2600, 1460));

            // Machine layers share one 816 x 624 canvas in the supplied art.
            Transform machine = Node("Machine", canvas, new Vector2(0, 60), new Vector2(816, 624));
            machine.localScale = Vector3.one * 1.45f;
            var full = new Vector2(816, 624);
            Picture("Reel Backs", machine, "reel_backs", Vector2.zero, full);

            var reels = new Reel[3];
            float[] reelX = { -125f, 5f, 135f };
            for (int i = 0; i < reels.Length; i++) reels[i] = CreateReel(machine, i, new Vector2(reelX[i], -39f));

            Picture("Frame", machine, "machine_frame", Vector2.zero, full);
            Image lever = Picture("Lever", machine, "lever_up", Vector2.zero, full);
            Button leverButton = HitArea("Lever Button", machine, new Vector2(311, -100), new Vector2(120, 290));

            Text balance = Panel("Balance", canvas, new Vector2(-770, 180));
            Text win = Panel("Win", canvas, new Vector2(-770, 0));
            Text bet = Panel("Bet", canvas, new Vector2(770, 180));
            Button lower = SpriteButton("Lower Bet", canvas, "left", new Vector2(700, 60), new Vector2(100, 100));
            Button raise = SpriteButton("Raise Bet", canvas, "right", new Vector2(840, 60), new Vector2(100, 100));

            Text paytableLabel = Panel("Paytable Button", canvas, new Vector2(770, -110));
            paytableLabel.text = "PAYTABLE";
            Button paytableButton = paytableLabel.transform.parent.gameObject.AddComponent<Button>();
            paytableButton.GetComponent<Image>().raycastTarget = true;

            Text message = Label("Message", canvas, new Vector2(0, -470), new Vector2(1200, 80), 48);

            GameObject paytable = Popup("Paytable Popup", canvas, out Text paytableText);
            Button close = SpriteButton("Close", paytable.transform, "close", new Vector2(390, 180), new Vector2(100, 100));

            GameObject refill = Popup("Refill Popup", canvas, out Text refillText);
            refillText.text = "Out of coins.\nRefill your balance?";
            Button yes = SpriteButton("Yes", refill.transform, "yes", new Vector2(-170, -130), new Vector2(260, 100));
            Button no = SpriteButton("No", refill.transform, "no", new Vector2(170, -130), new Vector2(260, 100));

            var game = new SerializedObject(new GameObject("Slot Machine").AddComponent<SlotGame.SlotMachine>());
            // Order must match SlotMath: Seven, Cherry, Bell, BAR.
            SetArray(game, "symbolSprites", Load("symbol_seven"), Load("symbol_cherry"), Load("symbol_bell"), Load("symbol_bar"));
            SetArray(game, "reels", reels);
            Set(game, "leverUp", Load("lever_up"));
            Set(game, "leverDown", Load("lever_down"));
            Set(game, "lever", lever);
            Set(game, "leverButton", leverButton);
            Set(game, "lowerBetButton", lower);
            Set(game, "raiseBetButton", raise);
            Set(game, "paytableButton", paytableButton);
            Set(game, "closePaytableButton", close);
            Set(game, "yesButton", yes);
            Set(game, "noButton", no);
            Set(game, "paytablePopup", paytable);
            Set(game, "refillPopup", refill);
            Set(game, "balanceText", balance);
            Set(game, "betText", bet);
            Set(game, "winText", win);
            Set(game, "messageText", message);
            Set(game, "paytableText", paytableText);
            game.ApplyModifiedPropertiesWithoutUndo();

            paytable.SetActive(false);
            refill.SetActive(false);

            System.IO.Directory.CreateDirectory("Assets/SlotMachine/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Slot machine scene built. Press Play.");
        }

        private static void ImportSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art.TrimEnd('/') }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static void CreateEventSystem()
        {
            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        private static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Picture(string name, Transform parent, string sprite, Vector2 position, Vector2 size)
        {
            var image = Node(name, parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = Load(sprite);
            image.raycastTarget = false;
            return image;
        }

        private static Reel CreateReel(Transform parent, int index, Vector2 position)
        {
            RectTransform window = Node("Reel " + (index + 1), parent, position, new Vector2(108, 210));
            window.gameObject.AddComponent<RectMask2D>();
            var reel = window.gameObject.AddComponent<Reel>();

            var cells = new Image[5];
            for (int i = 0; i < cells.Length; i++)
                cells[i] = Picture("Cell " + i, window, "symbol_seven", new Vector2(0, (i - 2) * 90), new Vector2(96, 96));

            var serialized = new SerializedObject(reel);
            SetArray(serialized, "cells", cells);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return reel;
        }

        private static Button HitArea(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var image = Node(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = Color.clear;
            return image.gameObject.AddComponent<Button>();
        }

        private static Button SpriteButton(string name, Transform parent, string prefix, Vector2 position, Vector2 size)
        {
            Image image = Picture(name, parent, prefix + "_normal", position, size);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;

            var states = new SpriteState
            {
                highlightedSprite = Load(prefix + "_hover"),
                pressedSprite = Load(prefix + "_pressed"),
                disabledSprite = Load(prefix + "_disabled") // null for Yes/No
            };
            button.spriteState = states;
            return button;
        }

        private static Text Label(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Node(name, parent, position, size).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Text Panel(string name, Transform parent, Vector2 position)
        {
            Image box = Picture(name, parent, "panel", position, new Vector2(320, 140));
            return Label("Label", box.transform, Vector2.zero, box.rectTransform.sizeDelta, 40);
        }

        private static GameObject Popup(string name, Transform parent, out Text body)
        {
            Image box = Picture(name, parent, "popup", Vector2.zero, new Vector2(960, 500));
            box.raycastTarget = true; // blocks clicks on the machine behind it
            body = Label("Body", box.transform, new Vector2(0, 20), new Vector2(760, 380), 46);
            return box.gameObject;
        }

        private static void Set(SerializedObject target, string field, Object value) =>
            target.FindProperty(field).objectReferenceValue = value;

        private static void SetArray(SerializedObject target, string field, params Object[] values)
        {
            SerializedProperty array = target.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}

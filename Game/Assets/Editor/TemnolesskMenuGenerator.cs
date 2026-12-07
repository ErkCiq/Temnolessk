using System;
using System.Linq;
using TMPro;
using Temnolessk.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Temnolessk.EditorTools
{
    // Generates editable scene objects once; no runtime generation is required.
    public static class TemnolesskMenuGenerator
    {
        private const string ScenePath = "Assets/Scenes/MainMenu.unity";
        private const string FontPath = "Assets/UI/Fonts/MenuCyrillic.asset";
        private const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789"
            + "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя"
            + " .,:;!?-—«»/()";
        private static readonly Color Ink = Hex("101713");
        private static readonly Color Panel = Hex("111814");
        private static readonly Color Gold = Hex("C6AD78");
        private static readonly Color Paper = Hex("E5DCC6");
        private static readonly Color Muted = Hex("A5AB9C");

        [MenuItem("Temnolessk/Generate Main Menu")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Temnolessk", "Exit Play Mode first.", "OK");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorUtility.DisplayDialog("Temnolessk", "MainMenu already exists. It will not be overwritten.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EnsureFolder("Assets/Scenes");
                TMP_FontAsset font = GetFont();
                if (font == null) return;

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(0, 0, -10);
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ink;

                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = .5f;
                var root = canvasObject.GetComponent<RectTransform>();
                var controller = canvasObject.AddComponent<TemnolesskMainMenu>();

                Block(root, "Background", 0, 0, 1, 1, Ink);
                Block(root, "Right field", .51f, 0, 1, 1, Hex("202C24"));
                Block(root, "Right inner field", .55f, .08f, .96f, .92f, Hex("19241D"));
                Block(root, "Left panel", 0, 0, .51f, 1, Panel);
                Block(root, "Vertical divider", .508f, .08f, .510f, .92f, Hex("665B42"));
                Frame(root, "Outer frame", .025f, .045f, .975f, .955f, Hex("514B39"));
                Frame(root, "Artwork frame", .575f, .15f, .935f, .85f, Hex("665B42"));

                Label(root, "Genre", .075f, .825f, .46f, .88f, "ТЕКСТОВАЯ РОЛЕВАЯ ИГРА", 22, Muted, font, TextAlignmentOptions.Left);
                Label(root, "Title", .075f, .715f, .46f, .83f, "ТЕМНОЛЕССК", 66, Gold, font, TextAlignmentOptions.Left, FontStyles.Bold);
                Block(root, "Title rule", .075f, .695f, .46f, .697f, Gold);
                Label(root, "Subtitle", .075f, .63f, .46f, .68f, "Мрачное фэнтези", 27, Paper, font, TextAlignmentOptions.Left);

                Button newGame = MenuButton(root, "NewGame", "Новая игра", .535f, true, true, font, controller.NewGame);
                Button continueButton = MenuButton(root, "Continue", "Продолжить", .445f, false, false, font, null);
                Button settings = MenuButton(root, "Settings", "Настройки", .355f, false, false, font, null);
                Button quit = MenuButton(root, "Quit", "Выход", .265f, true, false, font, controller.Quit);
                var nav = newGame.navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnDown = quit;
                newGame.navigation = nav;
                nav = quit.navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnUp = newGame;
                quit.navigation = nav;
                eventSystem.GetComponent<EventSystem>().firstSelectedGameObject = newGame.gameObject;

                var status = Label(root, "Status", .075f, .125f, .46f, .225f, "", 24, Muted, font, TextAlignmentOptions.TopLeft);
                controller.SetStatusLabel(status);
                EditorUtility.SetDirty(controller);
                Label(root, "Version", .075f, .055f, .46f, .10f, "v0.0.1 / Прототип", 20, Muted, font, TextAlignmentOptions.Left);
                Label(root, "Artwork placeholder", .61f, .49f, .90f, .57f, "ТЕМНОЛЕССК", 36, Gold, font, TextAlignmentOptions.Center);
                Label(root, "Artwork note", .61f, .40f, .90f, .49f, "Место для фоновой иллюстрации", 24, Muted, font, TextAlignmentOptions.Center);
                Block(root, "Artwork rule", .68f, .385f, .83f, .387f, Hex("665B42"));

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("Could not save MainMenu scene.");
                var oldScenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(oldScenes).ToArray();
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = canvasObject;
                Debug.Log("Temnolessk: MainMenu created. Test Play Mode and verify the active Build Profile scene list.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Temnolessk", "Generation stopped. See the Unity Console. No existing MainMenu was overwritten.", "OK");
            }
        }

        private static TMP_FontAsset GetFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null)
            {
                if (Glyphs.All(c => existing.HasCharacter(c))) return existing;
                throw new InvalidOperationException("Existing menu font is missing required characters. Inspect it before regenerating.");
            }
            // Use the font supplied with TMP Essential Resources, not a Windows system font.
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (source == null)
            {
                source = AssetDatabase.FindAssets("LiberationSans t:Font", new[] { "Assets" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(p => AssetDatabase.LoadAssetAtPath<Font>(p))
                    .FirstOrDefault(f => f != null);
            }
            if (source == null)
            {
                EditorUtility.DisplayDialog("Temnolessk", "Import TMP Essential Resources (Window > TextMeshPro > Import TMP Essential Resources), then run the generator again.", "OK");
                return null;
            }
            var font = TMP_FontAsset.CreateFontAsset(source);
            if (font == null) throw new InvalidOperationException("Could not create TMP font asset.");
            font.name = "MenuCyrillic";
            font.isMultiAtlasTexturesEnabled = true;
            if (!font.TryAddCharacters(Glyphs, out string missing))
                throw new InvalidOperationException("Font is missing characters: " + missing);
            EnsureFolder("Assets/UI/Fonts");
            AssetDatabase.CreateAsset(font, FontPath);
            if (font.material != null && !AssetDatabase.Contains(font.material))
                AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures)
                if (atlas != null && !AssetDatabase.Contains(atlas)) AssetDatabase.AddObjectToAsset(atlas, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        private static Button MenuButton(RectTransform parent, string name, string text, float y, bool enabled, bool primary, TMP_FontAsset font, UnityAction action)
        {
            var r = Rect(parent, name, .075f, y, .46f, y + .067f);
            var image = r.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = primary ? Hex("4A412C") : Hex("252F27");
            colors.highlightedColor = Hex("685738");
            colors.selectedColor = Hex("51472F");
            colors.pressedColor = Hex("38301F");
            colors.disabledColor = Hex("202721");
            colors.colorMultiplier = 1;
            colors.fadeDuration = .12f;
            button.colors = colors;
            Frame(r, "Border", 0, 0, 1, 1, enabled ? Hex("8C7952") : Hex("42483C"));
            Label(r, "Label", .035f, .08f, .965f, .92f, text, 30, enabled ? Paper : Hex("777E70"), font, TextAlignmentOptions.Center);
            button.interactable = enabled;
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        private static TextMeshProUGUI Label(RectTransform parent, string name, float x0, float y0, float x1, float y1, string text, float size, Color color, TMP_FontAsset font, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
        {
            var r = Rect(parent, name, x0, y0, x1, y1);
            var label = r.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.color = color;
            label.fontStyle = style;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .55f;
            label.fontSizeMax = size;
            label.fontSize = size;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(RectTransform parent, string name, float x0, float y0, float x1, float y1)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static void Block(RectTransform parent, string name, float x0, float y0, float x1, float y1, Color color)
        {
            var image = Rect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Frame(RectTransform parent, string name, float x0, float y0, float x1, float y1, Color color)
        {
            var r = Rect(parent, name, x0, y0, x1, y1);
            Edge(r, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -2), Vector2.zero, color);
            Edge(r, "Bottom", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 2), color);
            Edge(r, "Left", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(2, 0), color);
            Edge(r, "Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-2, 0), Vector2.zero, color);
        }

        private static void Edge(RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var r = Rect(parent, name, min.x, min.y, max.x, max.y);
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color color)) throw new ArgumentException(hex);
            return color;
        }
    }
}

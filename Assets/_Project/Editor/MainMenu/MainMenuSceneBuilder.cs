using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AshenMenu.EditorTools
{
    /// <summary>
    /// Builds the MainMenu and Prologue scenes from the generated art. Run from
    /// <b>Tools ▸ Ashen Menu ▸ Rebuild Scenes</b>; it also runs once automatically if the scenes are missing.
    /// Everything it creates is ordinary GameObjects, so the result can be edited by hand afterwards.
    /// </summary>
    [InitializeOnLoad]
    public static partial class MainMenuSceneBuilder
    {
        const string Art = "Assets/_Project/Art/";
        const string UIArt = Art + "UI/";
        const string FontsRoot = "Assets/_ThirdParty/Fonts/";
        const string AudioRoot = "Assets/_Project/Audio/";
        const string ScenesRoot = "Assets/_Project/Scenes/";
        public const string MainMenuScenePath = ScenesRoot + "MainMenu.unity";
        public const string PrologueScenePath = ScenesRoot + "Prologue.unity";

        // palette
        static readonly Color Ink = new Color32(34, 33, 42, 255);
        static readonly Color InkSoft = new Color32(34, 33, 42, 200);
        static readonly Color Slate = new Color32(58, 60, 78, 255);
        static readonly Color Ivory = new Color32(228, 223, 210, 255);
        static readonly Color Paper = new Color32(250, 248, 242, 255);
        static readonly Color Red = new Color32(124, 28, 31, 255);
        static readonly Color FadedRed = new Color32(150, 66, 58, 255);

        static Font fLogo, fCinzel, fCinzelSB, fGara, fGaraB, fFell, fFellI, fJP;

        static MainMenuSceneBuilder()
        {
            EditorApplication.delayCall += AutoBuildIfMissing;
        }

        static void AutoBuildIfMissing()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoBuildIfMissing;
                return;
            }
            if (File.Exists(MainMenuScenePath)) return;
            if (!File.Exists(UIArt + "Misc/White.png")) return; // art not imported yet
            if (SessionState.GetBool("AshenMenu.AutoBuilt", false)) return;
            SessionState.SetBool("AshenMenu.AutoBuilt", true);
            Debug.Log("[AshenMenu] Building MainMenu and Prologue scenes for the first time…");
            BuildAll(true);
        }

        [UnityEditor.MenuItem("Tools/Ashen Menu/Rebuild Scenes", false, 1)]
        public static void RebuildMenu()
        {
            // Сцены меню и пролога полностью собираются кодом, поэтому перед пересборкой копии не делаются
            BuildAll(true);
        }

        // Только пролог: сцена главного меню (и правки в ней вручную) не трогается
        [UnityEditor.MenuItem("Tools/Ashen Menu/Rebuild Prologue Only", false, 2)]
        public static void RebuildPrologueOnly()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[AshenMenu] Leave Play mode before rebuilding the prologue."); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path)) EditorSceneManager.SaveScene(active);
            EnsureImportSettings();
            LoadFonts();
            BuildPrologueScene();
            EditorSceneManager.OpenScene(PrologueScenePath);
            Debug.Log("[AshenMenu] Prologue rebuilt: " + PrologueScenePath);
        }

        [UnityEditor.MenuItem("Tools/Ashen Menu/Delete Save Files and Settings", false, 20)]
        public static void ClearPrefs()
        {
            foreach (var key in new[] { "exists", "chapter", "location", "level", "playtime", "scene", "date" }) PlayerPrefs.DeleteKey("ashen.save." + key);
            PlayerPrefs.DeleteKey("ashen.lastDifficulty");
            SaveSystem.DeleteAll();
            foreach (var key in new[] { "brightness", "resolution", "fullscreen", "quality", "vsync", "master", "music", "effects", "sensitivity", "invertY" }) PlayerPrefs.DeleteKey("ashen.settings." + key);
            PlayerPrefs.Save();
            Debug.Log("[AshenMenu] Save files (" + Application.persistentDataPath + "/Saves) and settings deleted.");
        }

        public static void BuildAll(bool openMenu)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[AshenMenu] Leave Play mode before rebuilding the scenes."); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path)) EditorSceneManager.SaveScene(active);
            EnsureImportSettings();
            LoadFonts();
            Directory.CreateDirectory(ScenesRoot);
            BuildPrologueScene();
            BuildMainMenuScene();
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(PrologueScenePath, true),
            };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != MainMenuScenePath && s.path != PrologueScenePath) scenes.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
            if (openMenu) EditorSceneManager.OpenScene(MainMenuScenePath);
            Debug.Log("[AshenMenu] Scenes built: " + MainMenuScenePath + ", " + PrologueScenePath);
        }

        // ------------------------------------------------------------------ assets
        static void EnsureImportSettings()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art" });
            bool changed = false;
            foreach (var g in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                // Не спрайты нарочно: текстуры 3D-моделей и служебные карты (карта растекания пролога)
                if (path.StartsWith(Art + "Models/") || path.Contains("_Reveal")) continue;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
                {
                    AshenAssetImporter.Configure(ti, path);
                    ti.SaveAndReimport();
                    changed = true;
                }
            }
            if (changed) AssetDatabase.Refresh();

            // hinted glyphs snap to the pixel grid, so small serif text stays sharp
            foreach (var g in AssetDatabase.FindAssets("t:Font", new[] { FontsRoot.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (AssetImporter.GetAtPath(path) is TrueTypeFontImporter fi && fi.fontRenderingMode != FontRenderingMode.HintedSmooth)
                {
                    fi.fontRenderingMode = FontRenderingMode.HintedSmooth;
                    fi.SaveAndReimport();
                }
            }
        }

        static void LoadFonts()
        {
            // Cinzel и IM Fell не содержат кириллицу: интерфейс набран EB Garamond, Cinzel остался только у логотипа
            fLogo = LoadFont("Cinzel/Cinzel-SemiBold.ttf");
            fCinzel = LoadFont("EBGaramond/EBGaramond-SemiBold.ttf");
            fCinzelSB = LoadFont("EBGaramond/EBGaramond-Bold.ttf");
            fGara = LoadFont("EBGaramond/EBGaramond-SemiBold.ttf");
            fGaraB = LoadFont("EBGaramond/EBGaramond-Bold.ttf");
            fFell = LoadFont("EBGaramond/EBGaramond-SemiBold.ttf");
            fFellI = AssetDatabase.LoadAssetAtPath<Font>("Assets/_ThirdParty/EB_Garamond/static/EBGaramond-SemiBoldItalic.ttf")
                ?? LoadFont("EBGaramond/EBGaramond-SemiBold.ttf"); // курсив EB Garamond (кириллица), если файла нет — прямой
            fJP = LoadFont("ShipporiMincho/ShipporiMincho-Bold-Subset.ttf");
        }

        static Font LoadFont(string rel)
        {
            var f = AssetDatabase.LoadAssetAtPath<Font>(FontsRoot + rel);
            if (f == null) Debug.LogWarning("[AshenMenu] Missing font " + rel);
            return f;
        }

        static Sprite S(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(UIArt + rel);
            if (s == null) s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + rel);
            if (s == null) Debug.LogWarning("[AshenMenu] Missing sprite " + rel);
            return s;
        }

        static Texture2D T(string rel)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(UIArt + rel);
            if (t == null) t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + rel);
            return t;
        }

        static AudioClip A(string rel) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + rel);

        // ------------------------------------------------------------------ generic UI helpers
        static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform R(GameObject go) => (RectTransform)go.transform;
        static RectTransform R(Component c) => (RectTransform)c.transform;

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.sizeDelta = size; rt.anchoredPosition = pos;
        }

        static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        }

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 TopRight = new Vector2(1f, 1f);
        static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Vector2 Left = new Vector2(0f, 0.5f);
        static readonly Vector2 Right = new Vector2(1f, 0.5f);

        static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var go = Node(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static RawImage Raw(Transform parent, string name, Texture tex, Color color)
        {
            var go = Node(name, parent);
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Txt(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, bool shadow = false, Color? shadowColor = null)
        {
            var go = Node(name, parent);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.gameObject.AddComponent<LocalizedText>();
            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = shadowColor ?? new Color(0f, 0f, 0f, 0.35f);
                sh.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        static ScreenPanel Panel(GameObject go, Vector2 hiddenOffset, bool startVisible = false, float show = 0.55f, float hide = 0.35f)
        {
            if (go.GetComponent<CanvasGroup>() == null) go.AddComponent<CanvasGroup>();
            var p = go.AddComponent<ScreenPanel>();
            p.hiddenOffset = hiddenOffset;
            p.startVisible = startVisible;
            p.showDuration = show;
            p.hideDuration = hide;
            return p;
        }

        static Color A_(Color c, float a) { c.a = a; return c; }

        static string Spaced(string s) => string.Join(" ", s.ToCharArray()).Replace("   ", "     ");

        // ------------------------------------------------------------------ camera / canvas / systems
        static Camera MakeCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;
            return cam;
        }

        static Canvas MakeCanvas(string name, Camera cam)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.pixelPerfect = false; // с анимированным меню pixel perfect пересчитывает весь холст каждый кадр
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<CanvasAspectMatcher>();
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        const string ProjectActionsPath = "Assets/InputSystem_Actions.inputactions";

        static void MakeEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            // Bind the UI module to the project's own action asset (its "UI" map) so the references are saved
            // with the scene. AssignDefaultActions() creates a temporary asset and throws when called twice.
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ProjectActionsPath);
            if (asset == null) return; // without an asset the module falls back to its built-in defaults at runtime
            InputActionReference Ref(string action)
            {
                var a = asset.FindAction("UI/" + action);
                return a != null ? InputActionReference.Create(a) : null;
            }
            module.actionsAsset = asset;
            module.point = Ref("Point");
            module.leftClick = Ref("Click");
            module.rightClick = Ref("RightClick");
            module.middleClick = Ref("MiddleClick");
            module.scrollWheel = Ref("ScrollWheel");
            module.move = Ref("Navigate");
            module.submit = Ref("Submit");
            module.cancel = Ref("Cancel");
            module.trackedDevicePosition = Ref("TrackedDevicePosition");
            module.trackedDeviceOrientation = Ref("TrackedDeviceOrientation");
        }

        static void MakeBrightness()
        {
            var go = new GameObject("Brightness Volume");
            go.AddComponent<Volume>();
            go.AddComponent<BrightnessController>();
        }

        static void Save(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
        }
    }
}

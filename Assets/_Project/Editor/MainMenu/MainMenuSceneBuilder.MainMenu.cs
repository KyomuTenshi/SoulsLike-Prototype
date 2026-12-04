using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu.EditorTools
{
    /// <summary>
    /// Main menu scene in the Drakengard 3 title-screen format: white page, large logo in the centre
    /// (title lettering over a logo artwork), centred small-caps menu framed by diamond markers,
    /// a big grey ornament in the lower-left corner and a grey prompt band along the bottom.
    /// </summary>
    public static partial class MainMenuSceneBuilder
    {
        struct Callout
        {
            public string title, sub; public float x, y; public bool above;
            public Callout(string t, string s, float x, float y, bool a) { title = t; sub = s; this.x = x; this.y = y; above = a; }
        }

        struct KeyCap
        {
            public string text; public float x, y; public bool hl;
            public KeyCap(string t, float x, float y, bool h) { text = t; this.x = x; this.y = y; hl = h; }
        }

        // white-page palette
        static readonly Color PageWhite = new Color32(251, 250, 248, 255);
        static readonly Color OrnamentGrey = new Color32(222, 221, 220, 255);
        static readonly Color TextDark = new Color32(62, 57, 57, 255);
        static readonly Color TextSelected = new Color32(22, 17, 17, 255);
        static readonly Color TextSoft = new Color32(118, 112, 112, 255);
        static readonly Color LogoInk = new Color32(54, 10, 14, 255);
        static readonly Color LogoRed = new Color32(118, 20, 26, 255);
        static readonly Color BandGrey = new Color32(136, 135, 135, 242);
        static readonly Color LineGrey = new Color32(196, 194, 193, 255);

        public const string LogoArtObjectName = "Logo Art (replace with your image)";

        // ------------------------------------------------------------------ MAIN MENU
        static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera();
            cam.backgroundColor = PageWhite;
            MakeEventSystem();
            MakeBrightness();

            var canvas = MakeCanvas("Menu Canvas", cam);
            var root = canvas.transform;

            BuildPage(root, out var ornamentLayer);

            var logo = BuildLogo(root);
            var title = BuildTitleScreen(root, out var pressText);

            var mainLayer = Node("Main Layer", root); Stretch(R(mainLayer));
            var menu = BuildMenuBlock(mainLayer.transform, out var mainList, out var optionsList, out var caption);
            var version = BuildVersion(mainLayer.transform);

            var dimmerImg = Img(root, "Dimmer", S("Misc/White.png"), A_(PageWhite, 0.78f), true);
            Stretch(dimmerImg.rectTransform);
            var dimmer = Panel(dimmerImg.gameObject, Vector2.zero, false, 0.45f, 0.4f);

            var settingsRoot = Node("Settings", root); Stretch(R(settingsRoot));
            var graphics = BuildSettingsPage(settingsRoot.transform, "Graphics", SettingsCategory.Graphics, new[]
            {
                ("brightness", "Screen Brightness", SettingValueView.Mode.Gauge),
                ("resolution", "Resolution", SettingValueView.Mode.Choice),
                ("fullscreen", "Screen Mode", SettingValueView.Mode.Choice),
                ("quality", "Graphics Quality", SettingValueView.Mode.Choice),
                ("vsync", "Vertical Sync", SettingValueView.Mode.Choice),
            });
            var sound = BuildSettingsPage(settingsRoot.transform, "Sound", SettingsCategory.Sound, new[]
            {
                ("master", "Master Volume", SettingValueView.Mode.Gauge),
                ("music", "Music Volume", SettingValueView.Mode.Gauge),
                ("effects", "Sound Effect Volume", SettingValueView.Mode.Gauge),
            });
            var gameplay = BuildSettingsPage(settingsRoot.transform, "Gameplay", SettingsCategory.Gameplay, new[]
            {
                ("sensitivity", "Controller Sensitivity", SettingValueView.Mode.Gauge),
                ("invert", "Vertical Orientation", SettingValueView.Mode.Choice),
                ("controls", "Controls", SettingValueView.Mode.None),
            });

            var controls = BuildControlsScreen(root, out var controlsList);
            var calibration = BuildCalibrationScreen(root, out var calibrationGauge);

            // the prompt band sits above pages and sub screens so its description is always readable
            var hint = BuildHintBar(root, out var hintBar);

            // NieR-style journal: difficulty page and save-file page (over everything except dialogs/loading)
            var journal = BuildJournal(root, true, out var difficultySelect, out var slotSelect);

            var dialog = BuildDialog(root);
            var loading = BuildLoadingScreen(root);
            var fadeImg = Img(root, "Fade", S("Misc/White.png"), PageWhite, false);
            Stretch(fadeImg.rectTransform);
            var fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0f; fade.blocksRaycasts = false; fade.interactable = false;

            var systems = new GameObject("Menu Systems");
            var audio = systems.AddComponent<MenuAudio>();
            audio.musicSource = systems.AddComponent<AudioSource>();
            audio.musicSource.playOnAwake = false;
            audio.sfxSource = systems.AddComponent<AudioSource>();
            audio.sfxSource.playOnAwake = false;
            const string ambient = "Assets/_ThirdParty/Game Piano Music/ogg/Piano 4.ogg";
            if (AssetImporter.GetAtPath(ambient) is AudioImporter ai && ai.defaultSampleSettings.loadType != AudioClipLoadType.Streaming)
            {
                var ss = ai.defaultSampleSettings;
                ss.loadType = AudioClipLoadType.Streaming;
                ai.defaultSampleSettings = ss;
                ai.SaveAndReimport();
            }
            audio.music = AssetDatabase.LoadAssetAtPath<AudioClip>(ambient) ?? A("Music/Music_Title_Loop.ogg");
            audio.musicBaseVolume = 0.9f; // the piano track is mastered quietly
            audio.move = A("SFX/UI_Move.wav");
            audio.confirm = A("SFX/UI_Confirm.wav");
            audio.back = A("SFX/UI_Back.wav");
            audio.pageTurn = A("SFX/UI_PageTurn.wav");
            audio.tick = A("SFX/UI_Tick.wav");
            audio.stamp = A("SFX/UI_Stamp.wav");
            audio.transition = A("SFX/UI_Transition.wav");

            var ctrl = systems.AddComponent<MenuController>();
            ctrl.showPressAnyButton = true;
            ctrl.newGameScene = "Prologue";
            ctrl.titleScreen = title;
            ctrl.pressAnyButton = pressText;
            ctrl.logoPanel = logo;
            ctrl.menuStrip = menu;
            ctrl.titleBlock = version;
            ctrl.hintBarPanel = hint;
            ctrl.hintBar = hintBar;
            ctrl.mainList = mainList;
            ctrl.optionsList = optionsList;
            ctrl.listCaption = caption;
            ctrl.dimmer = dimmer;
            ctrl.dialog = dialog;
            ctrl.fadeOverlay = fade;
            ctrl.graphicsSheet = graphics;
            ctrl.soundSheet = sound;
            ctrl.gameplaySheet = gameplay;
            ctrl.descriptionPanel = null;            // descriptions go to the bottom band, as in Drakengard 3
            ctrl.descriptionNote = hintBar.description;
            ctrl.controlsScreen = controls;
            ctrl.controlsList = controlsList;
            ctrl.calibrationScreen = calibration;
            ctrl.calibrationGauge = calibrationGauge;
            ctrl.loading = loading;
            ctrl.journal = journal;
            ctrl.difficultySelect = difficultySelect;
            ctrl.slotSelect = slotSelect;

            Save(scene, MainMenuScenePath);
        }

        // ------------------------------------------------------------------ page background
        static void BuildPage(Transform root, out RectTransform ornament)
        {
            var bg = Node("Background", root); Stretch(R(bg));
            var page = Img(bg.transform, "White Page", S("Misc/White.png"), PageWhite);
            Stretch(page.rectTransform);
            var parallax = bg.AddComponent<ParallaxBackground>();

            var orn = Img(bg.transform, "Corner Ornament", S("Ornaments/Ornament_Choirs.png"), OrnamentGrey);
            Place(orn.rectTransform, BottomLeft, Center, new Vector2(170f, 250f), new Vector2(1000f, 1000f));
            ornament = orn.rectTransform;

            var ash = Node("Ash", bg.transform); Stretch(R(ash));
            var af = ash.AddComponent<AshParticles>();
            af.sprites = new[] { S("Misc/Ash_Flake.png"), S("Misc/Soft_Dot.png") };
            af.count = 22; af.sizeRange = new Vector2(3f, 7f); af.fallSpeed = new Vector2(8f, 20f); af.wind = -10f;
            af.color = new Color(0.62f, 0.6f, 0.6f, 0.35f);

            var grain = Raw(bg.transform, "Grain", T("Overlay/Grain.png"), new Color(1f, 1f, 1f, 0.22f));
            Stretch(grain.rectTransform);
            grain.uvRect = new Rect(0f, 0f, 1920f / 512f, 1080f / 512f);

            parallax.layers = new[] { new ParallaxBackground.Layer { rect = orn.rectTransform, depth = 0.6f } };
            parallax.fog = new ParallaxBackground.FogBand[0];
            parallax.grain = grain;
            parallax.maxOffset = 22f;
            parallax.zoomAmplitude = 0f;
        }

        // ------------------------------------------------------------------ logo
        static ScreenPanel BuildLogo(Transform root)
        {
            var go = Node("Game Logo", root); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, 8f), false, 1.4f, 0.45f);

            // Logo artwork sits where the flower is on the Drakengard 3 title: right of centre, behind the lettering.
            var art = Img(go.transform, LogoArtObjectName, S("Emblem/Logo_Art.png"), Color.white);
            art.preserveAspect = true;
            Place(art.rectTransform, Center, Center, new Vector2(305f, 110f), new Vector2(770f, 646f));

            Outline WhiteOutline(Text t, float d)
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(1f, 1f, 1f, 0.95f);
                o.effectDistance = new Vector2(d, -d);
                return o;
            }

            var name = Txt(go.transform, "Logo – Eidolon", "Eidolon", fCinzelSB, 158, LogoInk, TextAnchor.MiddleCenter);
            Place(name.rectTransform, Center, Center, new Vector2(-115f, 145f), new Vector2(1200f, 190f));
            WhiteOutline(name, 3f);
            var sub = Txt(go.transform, "Logo – The Godless", "The Godless", fCinzelSB, 50, LogoInk, TextAnchor.MiddleRight);
            Place(sub.rectTransform, Center, Right, new Vector2(250f, 52f), new Vector2(700f, 64f));
            WhiteOutline(sub, 3f);
            return panel;
        }

        // ------------------------------------------------------------------ title screen (press any button)
        static ScreenPanel BuildTitleScreen(Transform root, out Text press)
        {
            var go = Node("Title Screen", root); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, -10f), false, 1.2f, 0.5f);
            press = Txt(go.transform, "Press Any Button", "Press Any Button", fCinzel, 36, TextDark, TextAnchor.MiddleCenter);
            Place(press.rectTransform, Center, Center, new Vector2(0f, -300f), new Vector2(900f, 56f));
            var copy = Txt(go.transform, "Copyright", "© 2026 Piperite Games", fGara, 22, A_(TextSoft, 0.9f), TextAnchor.MiddleCenter);
            Place(copy.rectTransform, Bottom, Bottom, new Vector2(0f, 40f), new Vector2(1700f, 30f));
            return panel;
        }

        // ------------------------------------------------------------------ centred menu
        static ScreenPanel BuildMenuBlock(Transform parent, out MenuList mainList, out MenuList optionsList, out Text caption)
        {
            var go = Node("Menu", parent); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, -14f), false, 0.6f, 0.35f);

            caption = Txt(go.transform, "Caption", string.Empty, fCinzel, 24, TextSoft, TextAnchor.MiddleCenter);
            Place(caption.rectTransform, Center, Center, new Vector2(0f, -196f), new Vector2(600f, 34f));

            mainList = BuildCentredList(go.transform, "Main List", new[]
            {
                ("new", "New Game"), ("load", "Load Game"), ("options", "Settings"), ("exit", "Exit"),
            });
            optionsList = BuildCentredList(go.transform, "Settings List", new[]
            {
                ("graphics", "Graphics"), ("sound", "Sound"), ("gameplay", "Gameplay"), ("return", "Return"),
            });
            return panel;
        }

        static MenuList BuildCentredList(Transform parent, string name, (string id, string label)[] entries)
        {
            var go = Node(name, parent);
            Place(R(go), Center, Top, new Vector2(0f, -232f), new Vector2(800f, 200f));
            var list = go.AddComponent<MenuList>();
            list.introStagger = 0.07f;
            list.introSlide = 0f;
            for (int i = 0; i < entries.Length; i++)
            {
                var item = MakeCentredItem(go.transform, entries[i].id, entries[i].label, 34, TextDark, TextSelected, TextDark);
                Place(R(item), Top, Center, new Vector2(0f, -18f - i * 38f), new Vector2(520f, 38f));
                list.items.Add(item);
            }
            return list;
        }

        static MenuItem MakeCentredItem(Transform parent, string id, string label, int size, Color normal, Color selected, Color markerColor, Font font = null)
        {
            var go = Node("Item – " + label, parent);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            go.AddComponent<CanvasGroup>();
            var item = go.AddComponent<MenuItem>();
            item.id = id;
            var mL = Img(go.transform, "Marker L", S("Ornaments/Marker_Diamond.png"), A_(markerColor, 0f));
            Place(mL.rectTransform, Center, Right, new Vector2(-120f, 1f), new Vector2(42f, 23f));
            var mR = Img(go.transform, "Marker R", S("Ornaments/Marker_Diamond.png"), A_(markerColor, 0f));
            Place(mR.rectTransform, Center, Right, new Vector2(120f, 1f), new Vector2(42f, 23f));
            mR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var t = Txt(go.transform, "Label", label, font ?? fCinzel, size, normal, TextAnchor.MiddleCenter);
            Place(t.rectTransform, Center, Center, Vector2.zero, new Vector2(700f, size + 12f));
            item.label = t;
            item.markers = new Graphic[] { mL, mR };
            item.hugMarkers = true;
            item.markerGap = 14f;
            item.normalColor = normal;
            item.selectedColor = selected;
            item.selectedNudge = 0f;
            return item;
        }

        static ScreenPanel BuildVersion(Transform parent)
        {
            var go = Node("Version", parent);
            Place(R(go), BottomRight, BottomRight, new Vector2(-90f, 100f), new Vector2(400f, 30f));
            var panel = Panel(go, Vector2.zero, false, 1f, 0.4f);
            var t = Txt(go.transform, "Text", "ver. 1.0.4", fFellI, 22, TextSoft, TextAnchor.MiddleRight);
            Stretch(t.rectTransform);
            return panel;
        }

        // ------------------------------------------------------------------ bottom band
        static ScreenPanel BuildHintBar(Transform parent, out HintBar bar)
        {
            var go = Node("Prompt Band", parent);
            var rt = R(go);
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, 38f); rt.anchoredPosition = new Vector2(0f, 42f);
            var panel = Panel(go, new Vector2(0f, -8f), false, 0.8f, 0.4f);

            var band = Img(go.transform, "Band", S("Misc/White.png"), BandGrey);
            Stretch(band.rectTransform);
            foreach (var (n, y) in new[] { ("Line Top", 4f), ("Line Bottom", -4f) })
            {
                var l = Img(go.transform, n, S("Misc/White.png"), new Color(1f, 1f, 1f, 0.9f));
                bool top = y > 0f;
                l.rectTransform.anchorMin = new Vector2(0f, top ? 1f : 0f); l.rectTransform.anchorMax = new Vector2(1f, top ? 1f : 0f);
                l.rectTransform.pivot = Center; l.rectTransform.sizeDelta = new Vector2(0f, 2f); l.rectTransform.anchoredPosition = new Vector2(0f, y);
                var g = Img(go.transform, n + " (grey)", S("Misc/White.png"), A_(BandGrey, 0.8f));
                g.rectTransform.anchorMin = l.rectTransform.anchorMin; g.rectTransform.anchorMax = l.rectTransform.anchorMax;
                g.rectTransform.pivot = Center; g.rectTransform.sizeDelta = new Vector2(0f, 2f); g.rectTransform.anchoredPosition = new Vector2(0f, y * 2f);
            }

            var descGo = Node("Description", go.transform);
            Place(R(descGo), Left, Left, new Vector2(160f, 0f), new Vector2(1100f, 36f));
            var desc = Txt(descGo.transform, "Text", string.Empty, fCinzel, 22, Color.white, TextAnchor.MiddleLeft);
            Stretch(desc.rectTransform);
            var note = descGo.AddComponent<DescriptionNote>();
            note.text = desc;

            var prompts = Txt(go.transform, "Prompts", string.Empty, fGara, 24, Color.white, TextAnchor.MiddleRight);
            Place(prompts.rectTransform, Right, Right, new Vector2(-160f, 0f), new Vector2(900f, 36f));

            bar = go.AddComponent<HintBar>();
            bar.description = note;
            bar.prompts = prompts;
            bar.keyColor = "#2F2828";
            return panel;
        }

        // ------------------------------------------------------------------ settings pages
        static SettingsSheet BuildSettingsPage(Transform parent, string title, SettingsCategory category,
                                               (string id, string label, SettingValueView.Mode mode)[] rows)
        {
            var go = Node(title + " Page", parent);
            Place(R(go), Center, Center, new Vector2(0f, 30f), new Vector2(1300f, 860f));
            var panel = Panel(go, new Vector2(0f, -16f), false, 0.5f, 0.3f);
            var sheet = go.AddComponent<SettingsSheet>();
            sheet.category = category;
            sheet.panel = panel;

            var blocker = go.AddComponent<Image>();
            blocker.color = new Color(1f, 1f, 1f, 0f); // swallows clicks behind the page

            var over = Txt(go.transform, "Over Title", "Settings", fCinzel, 28, TextSoft, TextAnchor.MiddleCenter);
            Place(over.rectTransform, Top, Center, new Vector2(0f, -20f), new Vector2(600f, 40f));
            var header = Txt(go.transform, "Header", title, fCinzelSB, 60, LogoInk, TextAnchor.MiddleCenter);
            Place(header.rectTransform, Top, Center, new Vector2(0f, -76f), new Vector2(900f, 76f));
            header.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 1f, 1f, 0.9f);
            sheet.header = header;
            var div = Img(go.transform, "Divider", S("Lines/Divider.png"), A_(TextSoft, 0.85f));
            Place(div.rectTransform, Top, Center, new Vector2(0f, -126f), new Vector2(720f, 30f));
            var instr = Txt(go.transform, "Instruction", "Use ↑ and ↓ to select an option and ← and → to adjust it.", fGara, 26, TextSoft, TextAnchor.MiddleCenter);
            Place(instr.rectTransform, Top, Center, new Vector2(0f, -170f), new Vector2(1100f, 40f));
            sheet.instruction = instr;

            var listGo = Node("Rows", go.transform);
            Place(R(listGo), Top, Top, new Vector2(0f, -220f), new Vector2(1040f, 560f));
            var list = listGo.AddComponent<MenuList>();
            list.introStagger = 0.04f;
            list.introSlide = 14f;
            float y = -28f;
            const float rowH = 54f;
            foreach (var r in rows)
            {
                var item = MakeSettingRow(listGo.transform, r.id, r.label, r.mode);
                Place(R(item), Top, Center, new Vector2(0f, y), new Vector2(1040f, rowH));
                list.items.Add(item);
                y -= rowH;
            }
            y -= 28f;
            foreach (var (id, label) in new[] { ("apply", "Apply Changes"), ("defaults", "Restore Default Settings"), ("return", "Return") })
            {
                var item = MakeSettingRow(listGo.transform, id, label, SettingValueView.Mode.None);
                Place(R(item), Top, Center, new Vector2(0f, y), new Vector2(1040f, rowH));
                list.items.Add(item);
                y -= rowH;
            }
            sheet.list = list;

            var stampGo = Node("Recorded Seal", go.transform);
            Place(R(stampGo), TopRight, Center, new Vector2(-150f, -110f), new Vector2(150f, 150f));
            stampGo.transform.localEulerAngles = new Vector3(0f, 0f, 11f);
            stampGo.AddComponent<CanvasGroup>();
            var seal = Img(stampGo.transform, "Seal", S("Misc/Seal_Recorded.png"), Color.white);
            Stretch(seal.rectTransform);
            sheet.stamp = stampGo.AddComponent<SavedStamp>();
            return sheet;
        }

        static MenuItem MakeSettingRow(Transform parent, string id, string label, SettingValueView.Mode mode)
        {
            var go = Node("Row – " + label, parent);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            go.AddComponent<CanvasGroup>();
            var item = go.AddComponent<MenuItem>();
            item.id = id;

            var band = Img(go.transform, "Selection Band", S("Brush/Brush_Highlight.png"), new Color(0.55f, 0.53f, 0.53f, 0f));
            Place(band.rectTransform, Left, Left, new Vector2(0f, 0f), new Vector2(760f, 52f));
            band.type = Image.Type.Filled;
            band.fillMethod = Image.FillMethod.Horizontal;
            band.fillOrigin = (int)Image.OriginHorizontal.Left;
            item.brush = band;
            item.brushMaxAlpha = 0.22f;

            var line = Img(go.transform, "Line", S("Misc/White.png"), LineGrey);
            line.rectTransform.anchorMin = new Vector2(0f, 0f); line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = Center; line.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            line.rectTransform.anchoredPosition = new Vector2(0f, 0f);

            var marker = Img(go.transform, "Marker", S("Ornaments/Marker_Diamond.png"), A_(LogoRed, 0f));
            Place(marker.rectTransform, Left, Center, new Vector2(26f, 2f), new Vector2(40f, 22f));

            var t = Txt(go.transform, "Label", label, fCinzel, 30, TextDark, TextAnchor.MiddleLeft);
            Place(t.rectTransform, Left, Left, new Vector2(58f, 2f), new Vector2(600f, 46f));

            item.label = t;
            item.markers = new Graphic[] { marker };
            item.normalColor = TextDark;
            item.selectedColor = TextSelected;
            item.selectedNudge = 6f;

            if (mode != SettingValueView.Mode.None)
                item.valueView = MakeValueView(go.transform, mode, TextDark, new Vector2(800f, 2f));
            return item;
        }

        static SettingValueView MakeValueView(Transform parent, SettingValueView.Mode mode, Color ink, Vector2 pos, bool anchorLeft = true)
        {
            var go = Node("Value", parent);
            if (anchorLeft) Place(R(go), Left, Center, pos, new Vector2(440f, 56f));
            else Place(R(go), Center, Center, pos, new Vector2(440f, 56f));
            var view = go.AddComponent<SettingValueView>();
            view.mode = mode;
            view.inkColor = ink;

            Image Arrow(string name, float x, int dir)
            {
                var a = Img(go.transform, name, S("Ornaments/Arrow_Right.png"), A_(ink, 0f), true);
                Place(a.rectTransform, Center, Center, new Vector2(x, 0f), new Vector2(24f, 30f));
                if (dir < 0) a.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                var relay = a.gameObject.AddComponent<ValueClickRelay>();
                relay.view = view; relay.arrowDirection = dir;
                return a;
            }

            if (mode == SettingValueView.Mode.Choice)
            {
                view.leftArrow = Arrow("Arrow Left", -150f, -1);
                view.rightArrow = Arrow("Arrow Right", 150f, 1);
                var v = Txt(go.transform, "Value Text", "—", fGara, 32, ink, TextAnchor.MiddleCenter, true, new Color(0f, 0f, 0f, 0.2f));
                Place(v.rectTransform, Center, Center, Vector2.zero, new Vector2(280f, 50f));
                view.valueText = v;
            }
            else if (mode == SettingValueView.Mode.Gauge)
            {
                view.leftArrow = Arrow("Arrow Left", -212f, -1);
                var small = Img(go.transform, "Ink Dot (min)", S("Slider/Dot_Small.png"), A_(ink, 0.95f));
                Place(small.rectTransform, Center, Center, new Vector2(-182f, 0f), new Vector2(18f, 18f));
                var segs = new Image[10];
                for (int i = 0; i < 10; i++)
                {
                    var s = Img(go.transform, "Segment " + (i + 1), S("Slider/Seg_Off.png"), ink, true);
                    Place(s.rectTransform, Center, Center, new Vector2(-155f + i * 15.5f, 0f), new Vector2(12f, 33f));
                    var relay = s.gameObject.AddComponent<ValueClickRelay>();
                    relay.view = view; relay.segmentIndex = i;
                    segs[i] = s;
                }
                var large = Img(go.transform, "Ink Dot (max)", S("Slider/Dot_Large.png"), A_(ink, 0.95f));
                Place(large.rectTransform, Center, Center, new Vector2(20f, 0f), new Vector2(30f, 30f));
                var num = Txt(go.transform, "Number", "", fGara, 26, A_(ink, 0.8f), TextAnchor.MiddleCenter);
                Place(num.rectTransform, Center, Center, new Vector2(78f, 2f), new Vector2(80f, 40f));
                view.rightArrow = Arrow("Arrow Right", 132f, 1);
                view.segments = segs;
                view.segmentOn = S("Slider/Seg_On.png");
                view.segmentOff = S("Slider/Seg_Off.png");
                view.numberText = num;
            }
            return view;
        }

        // ------------------------------------------------------------------ controls screen
        static ScreenPanel BuildControlsScreen(Transform root, out MenuList backList)
        {
            var go = Node("Controls Screen", root); Stretch(R(go));
            var panel = Panel(go, Vector2.zero, false, 0.5f, 0.35f);
            var bg = Img(go.transform, "White Page", S("Misc/White.png"), PageWhite, true);
            Stretch(bg.rectTransform);
            var orn = Img(go.transform, "Corner Ornament", S("Ornaments/Ornament_Choirs.png"), A_(OrnamentGrey, 0.7f));
            Place(orn.rectTransform, BottomLeft, Center, new Vector2(170f, 250f), new Vector2(1000f, 1000f));

            var over = Txt(go.transform, "Over Title", "Settings · Gameplay", fCinzel, 26, TextSoft, TextAnchor.MiddleCenter);
            Place(over.rectTransform, Top, Center, new Vector2(0f, -56f), new Vector2(900f, 40f));
            var header = Txt(go.transform, "Header", "Controls", fCinzelSB, 60, LogoInk, TextAnchor.MiddleCenter);
            Place(header.rectTransform, Top, Center, new Vector2(0f, -110f), new Vector2(900f, 76f));
            var div = Img(go.transform, "Divider", S("Lines/Divider.png"), A_(TextSoft, 0.85f));
            Place(div.rectTransform, Top, Center, new Vector2(0f, -160f), new Vector2(620f, 28f));

            var listGo = Node("Back", go.transform);
            Place(R(listGo), TopLeft, TopLeft, new Vector2(0f, -90f), new Vector2(500f, 60f));
            backList = listGo.AddComponent<MenuList>();
            var back = MakeCentredItem(listGo.transform, "back", "Back", 32, TextDark, TextSelected, LogoRed);
            Place(R(back), TopLeft, Center, new Vector2(220f, -20f), new Vector2(260f, 44f));
            backList.items.Add(back);

            var diagram = Img(go.transform, "Keyboard & Mouse", S("Controls/Keyboard_Mouse_Dark.png"), Color.white);
            Place(diagram.rectTransform, Center, Center, new Vector2(0f, -20f), new Vector2(1600f, 700f));

            Vector2 P(float x, float y) => new Vector2(x - 800f, 350f - y);
            var keys = new[]
            {
                new KeyCap("Esc", 149, 279, true), new KeyCap("1", 236, 279, false), new KeyCap("2", 294, 279, false), new KeyCap("3", 352, 279, false), new KeyCap("4", 410, 279, false), new KeyCap("5", 468, 279, false), new KeyCap("6", 526, 279, false), new KeyCap("7", 584, 279, false), new KeyCap("8", 642, 279, false), new KeyCap("9", 700, 279, false), new KeyCap("0", 758, 279, false), new KeyCap("-", 816, 279, false), new KeyCap("=", 874, 279, false), new KeyCap("Back", 946, 279, false),
                new KeyCap("Tab", 164, 337, true), new KeyCap("Q", 236, 337, true), new KeyCap("W", 294, 337, true), new KeyCap("E", 352, 337, true), new KeyCap("R", 410, 337, false), new KeyCap("T", 468, 337, false), new KeyCap("Y", 526, 337, false), new KeyCap("U", 584, 337, false), new KeyCap("I", 642, 337, false), new KeyCap("O", 700, 337, false), new KeyCap("P", 758, 337, false), new KeyCap("[", 816, 337, false), new KeyCap("]", 874, 337, false), new KeyCap("\\", 932, 337, false),
                new KeyCap("Caps", 171, 395, false), new KeyCap("A", 250, 395, true), new KeyCap("S", 308, 395, true), new KeyCap("D", 366, 395, true), new KeyCap("F", 424, 395, true), new KeyCap("G", 482, 395, false), new KeyCap("H", 540, 395, false), new KeyCap("J", 598, 395, false), new KeyCap("K", 656, 395, false), new KeyCap("L", 714, 395, false), new KeyCap(";", 772, 395, false), new KeyCap("'", 830, 395, false), new KeyCap("Enter", 910, 395, false),
                new KeyCap("Shift", 185, 453, true), new KeyCap("Z", 280, 453, false), new KeyCap("X", 338, 453, false), new KeyCap("C", 396, 453, false), new KeyCap("V", 454, 453, false), new KeyCap("B", 512, 453, false), new KeyCap("N", 570, 453, false), new KeyCap("M", 628, 453, false), new KeyCap(",", 686, 453, false), new KeyCap(".", 744, 453, false), new KeyCap("/", 802, 453, false), new KeyCap("Shift", 867, 453, true),
                new KeyCap("Ctrl", 164, 511, false), new KeyCap("Alt", 243, 511, false), new KeyCap("Space", 468, 511, true), new KeyCap("Alt", 693, 511, false), new KeyCap("Ctrl", 772, 511, false),
            };
            var keyRoot = Node("Key Caps", diagram.transform); Stretch(R(keyRoot));
            foreach (var k in keys)
            {
                var t = Txt(keyRoot.transform, "Key " + k.text, k.text, fGara, k.text.Length > 1 ? 15 : 19, k.hl ? Color.white : A_(TextDark, 0.7f), TextAnchor.MiddleCenter);
                Place(t.rectTransform, Center, Center, P(k.x, k.y + 1f), new Vector2(90f, 30f));
            }
            var callouts = new[]
            {
                new Callout("General Movement", "W / A / S / D", 260, 105, true),
                new Callout("Interact · Pick Up", "E", 520, 105, true),
                new Callout("Journal", "Tab", 60, 150, true),
                new Callout("Sprint · Jump", "Shift · Space", 330, 610, false),
                new Callout("Lantern", "F — light / extinguish", 760, 610, false),
                new Callout("Prayer of Ash", "Q — offer a relic", 40, 610, false),
                new Callout("Pause", "Esc", 40, 40, true),
                new Callout("Aim · Focus", "Right Mouse", 1450, 120, true),
                new Callout("Strike", "Left Mouse", 1150, 120, true),
            };
            var calloutRoot = Node("Callouts", diagram.transform); Stretch(R(calloutRoot));
            foreach (var c in callouts)
            {
                float ty = c.above ? c.y - 4f : c.y + 10f;
                float sy = c.above ? c.y + 16f : c.y + 32f;
                var t = Txt(calloutRoot.transform, "Callout " + c.title, c.title, fCinzelSB, 19, LogoRed, TextAnchor.MiddleLeft);
                Place(t.rectTransform, Center, Left, P(c.x, ty), new Vector2(320f, 26f));
                var s = Txt(calloutRoot.transform, "Callout " + c.title + " (keys)", c.sub, fFellI, 21, TextDark, TextAnchor.MiddleLeft);
                Place(s.rectTransform, Center, Left, P(c.x, sy), new Vector2(320f, 26f));
            }
            return panel;
        }

        // ------------------------------------------------------------------ brightness calibration
        static ScreenPanel BuildCalibrationScreen(Transform root, out SettingValueView gauge)
        {
            var go = Node("Brightness Calibration", root); Stretch(R(go));
            var panel = Panel(go, Vector2.zero, false, 0.5f, 0.35f);
            var bg = Img(go.transform, "Black", S("Misc/White.png"), Color.black, true);
            Stretch(bg.rectTransform);
            var instr = Txt(go.transform, "Instruction", "Adjust until only the right image is visible.", fGaraB, 34, Ivory, TextAnchor.MiddleLeft, true);
            Place(instr.rectTransform, TopLeft, Left, new Vector2(258f, -173f), new Vector2(1200f, 50f));
            foreach (var (name, sprite, x) in new[] { ("Dark Crest", "Calibration/Crest_Dark.png", -300f), ("Light Crest", "Calibration/Crest_Light.png", 300f) })
            {
                var glow = Img(go.transform, name + " Glow", S("Misc/Soft_Dot.png"), new Color(1f, 1f, 1f, 0.07f));
                Place(glow.rectTransform, Center, Center, new Vector2(x, 20f), new Vector2(560f, 680f));
                var crest = Img(go.transform, name, S(sprite), Color.white);
                Place(crest.rectTransform, Center, Center, new Vector2(x, 20f), new Vector2(340f, 440f));
            }
            gauge = MakeValueView(go.transform, SettingValueView.Mode.Gauge, Ivory, new Vector2(40f, -372f), false);
            gauge.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            var hint = Txt(go.transform, "Hint", "Enter / Esc  —  return", fFellI, 24, A_(Ivory, 0.55f), TextAnchor.MiddleCenter);
            Place(hint.rectTransform, Bottom, Center, new Vector2(0f, 120f), new Vector2(800f, 34f));
            return panel;
        }

        // ------------------------------------------------------------------ dialog (grey band across the screen)
        static DialogBox BuildDialog(Transform root)
        {
            var go = Node("Dialog", root); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, -10f), false, 0.4f, 0.28f);
            var box = go.AddComponent<DialogBox>();
            box.panel = panel;

            var band = Img(go.transform, "Band", S("Misc/White.png"), BandGrey, true);
            band.rectTransform.anchorMin = new Vector2(0f, 0.5f); band.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            band.rectTransform.pivot = Center; band.rectTransform.sizeDelta = new Vector2(0f, 260f);
            band.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            box.sheet = band.rectTransform;
            box.sheetHeightPlain = 260f;
            box.sheetHeightDetails = 440f;
            foreach (var top in new[] { true, false })
            {
                var l = Img(band.transform, top ? "Line Top" : "Line Bottom", S("Misc/White.png"), new Color(1f, 1f, 1f, 0.9f));
                l.rectTransform.anchorMin = new Vector2(0f, top ? 1f : 0f); l.rectTransform.anchorMax = new Vector2(1f, top ? 1f : 0f);
                l.rectTransform.pivot = Center; l.rectTransform.sizeDelta = new Vector2(0f, 2f);
                l.rectTransform.anchoredPosition = new Vector2(0f, top ? -7f : 7f);
            }

            var msg = Txt(band.transform, "Message", "", fCinzel, 32, Color.white, TextAnchor.UpperCenter);
            msg.lineSpacing = 1.15f;
            Place(msg.rectTransform, Top, Top, new Vector2(0f, -40f), new Vector2(1500f, 100f));
            box.message = msg;

            var details = Node("Record", band.transform);
            Place(R(details), Top, Top, new Vector2(0f, -140f), new Vector2(720f, 200f));
            var labels = Txt(details.transform, "Labels", "", fGara, 27, new Color(1f, 1f, 1f, 0.8f), TextAnchor.UpperLeft);
            labels.lineSpacing = 1.12f;
            Place(labels.rectTransform, Top, Top, Vector2.zero, new Vector2(700f, 200f));
            var values = Txt(details.transform, "Values", "", fGara, 27, Color.white, TextAnchor.UpperRight);
            values.lineSpacing = 1.12f;
            Place(values.rectTransform, Top, Top, Vector2.zero, new Vector2(700f, 200f));
            box.detailsRoot = details;
            box.detailLabels = labels;
            box.detailValues = values;

            var optGo = Node("Options", band.transform);
            Place(R(optGo), Bottom, Center, new Vector2(0f, 62f), new Vector2(760f, 50f));
            var list = optGo.AddComponent<MenuList>();
            list.horizontal = true;
            list.introStagger = 0.06f;
            list.introSlide = 0f;
            for (int i = 0; i < 3; i++)
            {
                var item = MakeCentredItem(optGo.transform, "option" + (i + 1), "Yes", 32, new Color(1f, 1f, 1f, 0.78f), Color.white, Color.white);
                Place(R(item), Center, Center, new Vector2((i - 1) * 230f, 0f), new Vector2(220f, 46f));
                list.items.Add(item);
            }
            box.options = list;
            return box;
        }

        // ------------------------------------------------------------------ loading screen
        static LoadingScreen BuildLoadingScreen(Transform root)
        {
            var go = Node("Loading Screen", root); Stretch(R(go));
            var panel = Panel(go, Vector2.zero, false, 0.9f, 0.6f);
            var ls = go.AddComponent<LoadingScreen>();
            ls.panel = panel;
            var bg = Img(go.transform, "White Page", S("Misc/White.png"), PageWhite, true);
            Stretch(bg.rectTransform);
            var orn = Img(go.transform, "Corner Ornament", S("Ornaments/Ornament_Choirs.png"), A_(OrnamentGrey, 0.6f));
            Place(orn.rectTransform, BottomLeft, Center, new Vector2(170f, 250f), new Vector2(1000f, 1000f));

            var quoteGo = Node("Journal Passage", go.transform);
            Place(R(quoteGo), Center, Center, new Vector2(0f, 40f), new Vector2(1500f, 300f));
            var qg = quoteGo.AddComponent<CanvasGroup>();
            var fl = Img(quoteGo.transform, "Fleuron", S("Ornaments/Fleuron_Icon.png"), A_(LogoRed, 0.7f));
            Place(fl.rectTransform, Top, Center, new Vector2(0f, -20f), new Vector2(46f, 46f));
            var q = Txt(quoteGo.transform, "Text", "", fFellI, 40, TextDark, TextAnchor.MiddleCenter);
            q.lineSpacing = 1.25f;
            Place(q.rectTransform, Center, Center, new Vector2(0f, -20f), new Vector2(1500f, 200f));
            ls.quote = q; ls.quoteGroup = qg;

            // the line the figure floats along; "Now Loading" sits under it so the figure never covers it
            var track = Img(go.transform, "Progress Track", S("Misc/White.png"), LineGrey);
            Place(track.rectTransform, BottomRight, Center, new Vector2(-330f, 92f), new Vector2(442f, 2.5f));
            var fill = Img(go.transform, "Progress Fill", S("Misc/White.png"), TextDark);
            Place(fill.rectTransform, BottomRight, Center, new Vector2(-330f, 92f), new Vector2(442f, 2.5f));
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = 0f;
            ls.progressTrack = track.rectTransform; ls.progressFill = fill;

            // walking silhouette of the heroine (4-frame cycle)
            var walk = new Sprite[4];
            for (int i = 0; i < 4; i++) walk[i] = S($"Loading/Eidolon_Walk_{i:00}.png");
            var wanderer = Img(go.transform, "Heroine Silhouette", walk[0], Color.white);
            wanderer.preserveAspect = true;
            Place(wanderer.rectTransform, BottomRight, Bottom, new Vector2(-551f, 86f), new Vector2(104f, 165f));
            ls.wanderer = wanderer; ls.walkFrames = walk;
            ls.framesPerSecond = 5f;
            ls.afterimages = new Image[0];
            ls.bobAmplitude = 0f;
            ls.swayDegrees = 0f;

            var label = Txt(go.transform, "Now Loading", "Now  Loading", fCinzelSB, 28, TextDark, TextAnchor.MiddleRight);
            Place(label.rectTransform, BottomRight, Right, new Vector2(-109f, 56f), new Vector2(500f, 40f));
            ls.loadingLabel = label;
            return ls;
        }
    }
}

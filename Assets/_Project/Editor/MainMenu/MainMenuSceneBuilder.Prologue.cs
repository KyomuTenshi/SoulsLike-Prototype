using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Shot = AshenMenu.PrologueController.Shot;
using CamMove = AshenMenu.PrologueController.Motion;

namespace AshenMenu.EditorTools
{
    public static partial class MainMenuSceneBuilder
    {
        // Пролог первого акта: анимированные иллюстрации и текст по сценарию (иллюстрации временные — Art/UI/Prologue)
        static void BuildPrologueScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera();
            cam.backgroundColor = Color.black;
            MakeEventSystem();
            MakeBrightness();
            var canvas = MakeCanvas("Prologue Canvas", cam);
            var root = canvas.transform;

            var black = Img(root, "Black", S("Misc/White.png"), Color.black);
            Stretch(black.rectTransform);

            var ctrl = new GameObject("Prologue").AddComponent<PrologueController>();

            // Сцена: рамка с картинкой двигается внутри, «Stage» вздрагивает при падении кубка
            var stage = Node("Stage", root);
            Stretch(R(stage));
            var frame = Node("Image Frame", stage.transform);
            Stretch(R(frame));
            ctrl.imageFrame = R(frame);
            ctrl.imageGroup = frame.AddComponent<CanvasGroup>();
            var image = Img(frame.transform, "Illustration", null, Color.white);
            Stretch(image.rectTransform);
            image.preserveAspect = true;
            ctrl.image = image;
            // Слой поверх иллюстрации: шаги карты завоеваний «растекаются» по ней (шейдер UI/MapReveal)
            var reveal = Img(frame.transform, "Map Reveal", null, Color.white);
            Stretch(reveal.rectTransform);
            reveal.preserveAspect = true;
            reveal.enabled = false;
            ctrl.revealImage = reveal;
            ctrl.revealShader = Shader.Find("UI/MapReveal");
            if (ctrl.revealShader == null) Debug.LogWarning("[AshenMenu] Shader UI/MapReveal not found (Assets/_Project/Shaders/UI_MapReveal.shader)");
            var frost = Img(frame.transform, "Frost", S("Overlay/Vignette.png"), new Color(0.85f, 0.92f, 1f, 0f));
            Stretch(frost.rectTransform);
            ctrl.frostOverlay = frost;

            var vig = Img(stage.transform, "Vignette", S("Overlay/Vignette.png"), Color.white);
            Stretch(vig.rectTransform);

            var snow = Node("Snow", stage.transform);
            Stretch(R(snow));
            snow.AddComponent<CanvasGroup>().blocksRaycasts = false;
            ctrl.snowLayer = R(snow);
            ctrl.snowFlake = S("Misc/White.png");

            // Текст: по центру на чёрном экране, внизу — под иллюстрацией (как в визуальной новелле)
            var center = Txt(root, "Center Text", "", fGara, 40, Ivory, TextAnchor.MiddleCenter, true, new Color(0f, 0f, 0f, 0.6f));
            Place(center.rectTransform, Center, Center, Vector2.zero, new Vector2(1400f, 400f));
            center.lineSpacing = 1.25f;
            center.horizontalOverflow = HorizontalWrapMode.Wrap;
            center.verticalOverflow = VerticalWrapMode.Overflow;
            ctrl.centerText = center;

            var box = Img(root, "Text Box", S("Misc/White.png"), new Color(0f, 0f, 0f, 0.62f));
            Place(box.rectTransform, Bottom, Bottom, Vector2.zero, new Vector2(1920f, 230f));
            ctrl.bottomBox = box.gameObject.AddComponent<CanvasGroup>();
            var bottom = Txt(box.transform, "Narration", "", fGara, 34, Ivory, TextAnchor.UpperLeft, true, new Color(0f, 0f, 0f, 0.6f));
            Stretch(bottom.rectTransform, 260f, 260f, 40f, 30f);
            bottom.lineSpacing = 1.2f;
            bottom.horizontalOverflow = HorizontalWrapMode.Wrap;
            bottom.verticalOverflow = VerticalWrapMode.Overflow;
            ctrl.bottomText = bottom;

            // Титр
            var title = Node("Title", root);
            Stretch(R(title));
            ctrl.titleGroup = title.AddComponent<CanvasGroup>();
            var name = Txt(title.transform, "Eidolon", "EIDOLON", fLogo, 120, Ivory, TextAnchor.MiddleCenter);
            Place(name.rectTransform, Center, Center, new Vector2(0f, 40f), new Vector2(1400f, 160f));
            var sub = Txt(title.transform, "The Godless", "The Godless", fLogo, 44, A_(Ivory, 0.8f), TextAnchor.MiddleCenter);
            Place(sub.rectTransform, Center, Center, new Vector2(0f, -60f), new Vector2(900f, 60f));

            var hint = Txt(root, "Skip Hint", "Enter — далее     Esc — пропустить", fGara, 22, A_(Ivory, 0.35f), TextAnchor.MiddleRight);
            Place(hint.rectTransform, TopRight, Right, new Vector2(-40f, -36f), new Vector2(700f, 30f));
            ctrl.skipHint = hint;

            Sprite P(string file) => S("Prologue/" + file);
            ctrl.shots = new[]
            {
                new Shot { text = "Я служил королю, который не проиграл ни одной войны.", hold = 2.5f },
                new Shot { image = P("Prologue_01_Banner.jpg"), motion = CamMove.PanRight, hold = 2f,
                    text = "Он брал города без осад: открывал им ворота словом, а если слово не помогало — мечом. Его любила половина королевства. Другая половина боялась. Он считал, что это одно и то же." },
                // Карта: королевство растёт — три завоевания одно за другим растекаются красным по карте
                new Shot { image = P("Prologue_Map_01.png"), motion = CamMove.ZoomIn, hold = 2f, text = "Говорили, ему помогает само небо.",
                    stages = new[] { P("Prologue_Map_02.png"), P("Prologue_Map_03.png"), P("Prologue_Map_04.png") },
                    revealMap = T("Prologue/Prologue_Map_Reveal.png"), stageSeconds = 1.3f, stagePause = 0.3f },
                new Shot { image = P("Prologue_03_Sky.png"), flash = true },
                new Shot { image = P("Prologue_03_Sky.png"), motion = CamMove.ZoomOut, hold = 2.5f, text = "Небо молчало." },
                new Shot { silence = true, snow = true, hold = 4f, sound = A("SFX/Cup_Fall.wav") },
                new Shot { image = P("Prologue_04_Funeral.jpg"), motion = CamMove.PanLeft, snow = true, hold = 2f,
                    text = "Он умер, не допив. Лекари сказали — сердце. Священники сказали — воля Небес. Я не сказал ничего." },
                new Shot { image = P("Prologue_05_Vane.png"), motion = CamMove.ZoomIn, frost = true, snow = true, hold = 2.5f,
                    text = "В тот день остановился флюгер на западной башне. Я думал, это ничего не значит." },
                new Shot { snow = true, hold = 2f, text = "Прошло три года. Вассалы ушли. Острова подняли цены. Зима больше не уходит." },
                new Shot { snow = true, hold = 3f, text = "С тех пор снег не таял." },
            };

            var systems = new GameObject("Menu Systems");
            var audio = systems.AddComponent<MenuAudio>();
            audio.sfxSource = systems.AddComponent<AudioSource>();
            audio.sfxSource.playOnAwake = false;
            audio.musicSource = null;
            audio.move = A("SFX/UI_Move.wav");
            audio.confirm = A("SFX/UI_Confirm.wav");
            audio.back = A("SFX/UI_Back.wav");
            audio.pageTurn = A("SFX/UI_PageTurn.wav");
            audio.tick = A("SFX/UI_Tick.wav");
            audio.stamp = A("SFX/UI_Stamp.wav");
            audio.transition = A("SFX/UI_Transition.wav");
            ctrl.sfxSource = audio.sfxSource;

            var fadeImg = Img(root, "Fade", S("Misc/White.png"), Color.black);
            Stretch(fadeImg.rectTransform);
            fadeImg.raycastTarget = false;
            ctrl.fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
            ctrl.fade.blocksRaycasts = false;
            ctrl.menuScene = "MainMenu";

            Save(scene, PrologueScenePath);
        }
    }
}

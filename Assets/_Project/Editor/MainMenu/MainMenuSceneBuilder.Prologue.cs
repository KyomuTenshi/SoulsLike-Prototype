using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu.EditorTools
{
    public static partial class MainMenuSceneBuilder
    {
        static void BuildPrologueScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera();
            MakeEventSystem();
            MakeBrightness();
            var canvas = MakeCanvas("Prologue Canvas", cam);
            var root = canvas.transform;

            var bg = Img(root, "Dark Paper", S("Paper/Paper_Dark.png"), Color.white);
            Stretch(bg.rectTransform);
            var vig = Img(root, "Vignette", S("Overlay/Vignette.png"), Color.white);
            Stretch(vig.rectTransform);

            var page = Img(root, "Journal Page", S("Paper/Note_Prologue.png"), Color.white);
            Place(page.rectTransform, Center, Center, new Vector2(0f, 30f), new Vector2(1340f, 838f));

            var ctrl = new GameObject("Prologue").AddComponent<PrologueController>();

            var date = Txt(page.transform, "Date", "The first page", fFellI, 46, A_(Ink, 0.9f), TextAnchor.MiddleLeft);
            Place(date.rectTransform, TopLeft, Left, new Vector2(150f, -160f), new Vector2(1000f, 60f));
            ctrl.dateLine = date;

            var lines = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = -270f - i * 90f;
                var t = Txt(page.transform, "Line " + (i + 1), "", fGara, 38, new Color32(52, 44, 40, 255), TextAnchor.MiddleLeft);
                Place(t.rectTransform, TopLeft, Left, new Vector2(170f, y), new Vector2(1100f, 56f));
                lines[i] = t;
            }
            ctrl.lines = lines;

            // actions after the page is written: record the game into a save file, or return to the title
            var actGo = Node("Actions", root);
            Place(R(actGo), Bottom, Center, new Vector2(0f, 64f), new Vector2(1000f, 60f));
            var actPanel = Panel(actGo, new Vector2(0f, -10f), false, 0.6f, 0.3f);
            var actions = actGo.AddComponent<MenuList>();
            actions.horizontal = true;
            actions.introSlide = 0f;
            foreach (var (id, label, x) in new[] { ("save", "Record in the Journal", -230f), ("title", "Return to Title", 230f) })
            {
                var item = MakeCentredItem(actGo.transform, id, label, 30, A_(Ivory, 0.75f), Ivory, Ivory, fGaraB);
                Place(R(item), Center, Center, new Vector2(x, 0f), new Vector2(420f, 48f));
                actions.items.Add(item);
            }
            ctrl.actions = actions;
            ctrl.actionsPanel = actPanel;

            // the same save-file page as the menu, in Save mode
            var journal = BuildJournal(root, false, out _, out var slotSelect);
            ctrl.journal = journal;
            ctrl.slotSelect = slotSelect;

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

            var fadeImg = Img(root, "Fade", S("Misc/White.png"), Color.black);
            Stretch(fadeImg.rectTransform);
            ctrl.fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
            ctrl.menuScene = "MainMenu";

            Save(scene, PrologueScenePath);
        }
    }
}

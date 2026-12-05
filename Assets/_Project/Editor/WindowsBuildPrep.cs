using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace SG {
    // Tools/SoulsLike/Prepare Windows Build — платформа Windows x64, настройки окна, Mono (IL2CPP под Windows
    // с Mac не собирается), список сцен, и пробная компиляция скриптов игрока. Отчёт: Temp/build_prep.txt
    public static class WindowsBuildPrep
    {
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Prologue.unity",
            "Assets/_Project/Scenes/LocalOne.unity",
        };

        [MenuItem("Tools/SoulsLike/Prepare Windows Build")]
        public static void Prepare()
        {
            var sb = new StringBuilder();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
                sb.AppendLine("Платформа → Windows x64: " + (ok ? "ok" : "НЕ УДАЛОСЬ (нет модуля Windows Build Support?)"));
            }
            else sb.AppendLine("Платформа: Windows x64");

            var named = UnityEditor.Build.NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(named, ScriptingImplementation.Mono2x);
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = true;
            sb.AppendLine("Mono, 1920×1080, полноэкранное окно");

            EditorBuildSettings.scenes = Scenes.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            foreach (string p in Scenes)
                sb.AppendLine((File.Exists(p) ? "  сцена " : "  НЕТ СЦЕНЫ ") + p);
            AssetDatabase.SaveAssets();

            // Пробная компиляция скриптов игрока (без сборки контента): ловит код редактора в игровых скриптах
            string outDir = "Temp/PlayerScriptsCheck"; // относительно папки проекта
            var settings = new ScriptCompilationSettings { target = BuildTarget.StandaloneWindows64, group = BuildTargetGroup.Standalone };
            ScriptCompilationResult res = PlayerBuildInterface.CompilePlayerScripts(settings, outDir);
            sb.AppendLine($"Компиляция скриптов игрока: сборок {res.assemblies?.Count ?? 0}");

            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/build_prep.txt"), sb.ToString());
            Debug.Log("[BuildPrep]\n" + sb);
        }
    }
}

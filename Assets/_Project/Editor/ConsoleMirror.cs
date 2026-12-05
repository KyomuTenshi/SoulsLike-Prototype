using System.IO;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Копия консоли Unity в Temp/unity_console.log (ошибки и предупреждения + первые строки стека).
    // Файл очищается при входе в Play Mode.
    [InitializeOnLoad]
    static class ConsoleMirror
    {
        static readonly string LogPath = Path.Combine(Application.dataPath, "../Temp/unity_console.log");

        static ConsoleMirror()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.ExitingEditMode)
                try { File.WriteAllText(LogPath, ""); } catch { }
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            try
            {
                string head = type == LogType.Log ? "" : "\n    " + string.Join("\n    ", FirstLines(stack, 4));
                File.AppendAllText(LogPath, $"[{type}] {msg}{head}\n");
            }
            catch { }
        }

        static string[] FirstLines(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return new string[0];
            string[] lines = s.Split('\n');
            if (lines.Length <= n) return lines;
            string[] r = new string[n];
            System.Array.Copy(lines, r, n);
            return r;
        }
    }
}

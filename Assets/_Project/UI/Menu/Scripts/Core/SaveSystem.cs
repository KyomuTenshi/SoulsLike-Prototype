using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AshenMenu
{
    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>Gameplay tuning per difficulty. Read these from gameplay code (damage, enemy health, etc.).</summary>
    public static class DifficultyRules
    {
        public static float DamageTakenMultiplier(Difficulty d) => d switch { Difficulty.Easy => 0.6f, Difficulty.Hard => 1.5f, _ => 1f };
        public static float EnemyHealthMultiplier(Difficulty d) => d switch { Difficulty.Easy => 0.75f, Difficulty.Hard => 1.35f, _ => 1f };
        public static float HealingMultiplier(Difficulty d) => d switch { Difficulty.Easy => 1.4f, Difficulty.Hard => 0.8f, _ => 1f };

        public static string Label(Difficulty d) => Loc.T(d switch
        {
            Difficulty.Easy => "Лёгкая",
            Difficulty.Hard => "Сложная",
            _ => "Обычная",
        });

        public static string Describe(Difficulty d) => Loc.T(d switch
        {
            Difficulty.Easy => "Враги слабее, а вы получаете меньше урона.",
            Difficulty.Hard => "Враги крепче, а каждая рана глубже.",
            _ => "Обычная сложность по умолчанию.",
        });
    }

    /// <summary>One save file. Stored as JSON in persistentDataPath/Saves/slot_0N.json.</summary>
    [Serializable]
    public class SaveRecord
    {
        public int version = 1;
        public int slot;
        public string characterName = "Eidolon";
        public int level = 1;
        public string chapter = "Пролог";
        public string location = "Руины Сен-Вэля";
        public string scene = "Prologue";
        public float playSeconds;
        public long savedAtTicks;
        public Difficulty difficulty = Difficulty.Normal;

        public string SavedAtText => savedAtTicks <= 0 ? "—"
            : new DateTime(savedAtTicks).ToString("MM/dd/yyyy  HH:mm:ss", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Three save slots on disk plus the record of the session that is being played.
    /// New Game: <see cref="BeginNew"/> → play → <see cref="SaveTo"/>.
    /// Load Game: <see cref="BeginLoaded"/> → play → <see cref="SaveTo"/>.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;
        const string LastDifficultyKey = "ashen.lastDifficulty";

        /// <summary>The record of the game currently being played (null in the main menu before a game starts).</summary>
        public static SaveRecord Current { get; private set; }
        /// <summary>True when the current game came from Load Game rather than New Game.</summary>
        public static bool ContinuedSession { get; private set; }

        public static Difficulty CurrentDifficulty => Current != null ? Current.difficulty : LastDifficulty;

        public static Difficulty LastDifficulty
        {
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(LastDifficultyKey, (int)Difficulty.Normal), 0, 2);
            set { PlayerPrefs.SetInt(LastDifficultyKey, (int)value); PlayerPrefs.Save(); }
        }

        static string Folder => Path.Combine(Application.persistentDataPath, "Saves");
        static string PathFor(int slot) => Path.Combine(Folder, $"slot_{slot + 1:00}.json");

        public static SaveRecord Read(int slot)
        {
            if (slot < 0 || slot >= SlotCount) return null;
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;
            try
            {
                var r = JsonUtility.FromJson<SaveRecord>(File.ReadAllText(path));
                if (r != null) r.slot = slot;
                return r;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AshenMenu] Save slot {slot + 1} could not be read: {e.Message}");
                return null;
            }
        }

        public static bool HasAnySave()
        {
            for (int i = 0; i < SlotCount; i++) if (File.Exists(PathFor(i))) return true;
            return false;
        }

        public static void Write(SaveRecord record)
        {
            Directory.CreateDirectory(Folder);
            record.savedAtTicks = DateTime.Now.Ticks;
            string path = PathFor(record.slot);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(record, true));   // write to a temp file first so a crash never corrupts a slot
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static void Delete(int slot)
        {
            string path = PathFor(slot);
            if (File.Exists(path)) File.Delete(path);
        }

        public static void DeleteAll()
        {
            for (int i = 0; i < SlotCount; i++) Delete(i);
        }

        /// <summary>Starts a new game in <paramref name="slot"/> and writes its first record immediately.</summary>
        public static SaveRecord BeginNew(int slot, Difficulty difficulty, string scene)
        {
            Current = new SaveRecord { slot = slot, difficulty = difficulty, scene = scene };
            ContinuedSession = false;
            LastDifficulty = difficulty;
            Write(Current);
            return Current;
        }

        /// <summary>Makes the record in <paramref name="slot"/> the current game. Returns null if the slot is empty.</summary>
        public static SaveRecord BeginLoaded(int slot)
        {
            var r = Read(slot);
            if (r == null) return null;
            Current = r;
            ContinuedSession = true;
            return r;
        }

        /// <summary>Accumulates play time for the current game (call every frame from gameplay).</summary>
        public static void Tick(float deltaSeconds)
        {
            if (Current != null) Current.playSeconds += deltaSeconds;
        }

        /// <summary>Writes the current game into <paramref name="slot"/> (a save point / "record in the journal").</summary>
        public static void SaveTo(int slot)
        {
            if (Current == null) Current = new SaveRecord { difficulty = LastDifficulty };
            Current.slot = slot;
            Write(Current);
        }

        /// <summary>Used by scenes opened directly in the editor so they still have a game to save.</summary>
        public static void EnsureSession(string scene)
        {
            if (Current == null) Current = new SaveRecord { scene = scene, difficulty = LastDifficulty };
        }

        public static string FormatTime(float seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
        }
    }
}

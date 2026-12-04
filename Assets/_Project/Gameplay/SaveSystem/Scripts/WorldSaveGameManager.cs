using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SG {
    // EP122–125: сохранение и загрузка. Живёт между сценами (DontDestroyOnLoad): загрузка перезапускает сцену
    // и затем переносит данные из файла на нового игрока. Сохраняет точка доступа (BonfireInteractable); F5/F9 — для отладки.
    public class WorldSaveGameManager : MonoBehaviour
    {
        public static WorldSaveGameManager instance;

        public PlayerManager player;

        [Header("Save Data Writer")]
        SaveGameDataWriter saveGameDataWriter;

        [Header("Current Character Data")]
        // CHARACTER SLOT #
        public CharacterSaveData currentCharacterSaveData = new CharacterSaveData();
        [SerializeField] private string fileName = "CharacterSlot_01.json";

        [Header("SAVE/LOAD")]
        [SerializeField] bool saveGame;
        [SerializeField] bool loadGame;

        // Нет в туториале: там сохранение и загрузка — только галочками в инспекторе во время игры
        [Header("Debug Keys")]
        [Tooltip("F5 — сохранить, F9 — загрузить")]
        public bool useDebugKeys = true;

        bool isLoading;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else
            {
                // После загрузки в новой сцене есть свой менеджер — остаётся первый, с данными персонажа
                Destroy(gameObject);
                return;
            }

            // DontDestroyOnLoad работает только для корневых объектов
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        private void Update()
        {
            if (useDebugKeys && Keyboard.current != null)
            {
                if (Keyboard.current.f5Key.wasPressedThisFrame)
                    saveGame = true;
                else if (Keyboard.current.f9Key.wasPressedThisFrame)
                    loadGame = true;
            }

            if (saveGame)
            {
                saveGame = false;
                SaveGame();
            }
            else if (loadGame)
            {
                loadGame = false;
                LoadGame();
            }
        }

        // NEW GAME

        // SAVE GAME
        public bool HasSaveFile()
        {
            CreateDataWriter();
            return saveGameDataWriter.CheckIfSaveFileExists();
        }

        public void SaveGame()
        {
            if (isLoading)
                return;

            if (player == null)
                player = FindFirstObjectByType<PlayerManager>();

            if (player == null)
            {
                Debug.LogWarning("WorldSaveGameManager: на сцене нет игрока — сохранять нечего");
                return;
            }

            CreateDataWriter();

            // Pass along our characters data to the current save file
            player.SaveCharacterDataToCurrentSaveData(ref currentCharacterSaveData);

            // Write the current character data to a json file and save it on this device
            saveGameDataWriter.WriteCharacterDataToSaveFile(currentCharacterSaveData);

            Debug.Log("SAVING GAME...");
            Debug.Log("FILE SAVED AS: " + fileName);
        }

        // LOAD GAME
        public void LoadGame()
        {
            if (isLoading)
                return;

            // Decide load file based on character save slot
            CreateDataWriter();
            CharacterSaveData loadedData = saveGameDataWriter.LoadCharacterDataFromJson();

            // Файла нет (или он испорчен) — текущая игра продолжается как есть
            if (loadedData == null)
                return;

            currentCharacterSaveData = loadedData;
            StartCoroutine(LoadWorldSceneAsynchronously());
        }

        void CreateDataWriter()
        {
            saveGameDataWriter = new SaveGameDataWriter();
            saveGameDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
            saveGameDataWriter.dataSaveFileName = fileName;
        }

        private IEnumerator LoadWorldSceneAsynchronously()
        {
            isLoading = true;

            // В туториале грузится сцена с индексом 0. Здесь — текущая сцена (тестовая локация, если играешь в ней)
            Scene activeScene = SceneManager.GetActiveScene();
            AsyncOperation loadOperation = activeScene.buildIndex >= 0
                ? SceneManager.LoadSceneAsync(activeScene.buildIndex)
                : SceneManager.LoadSceneAsync(activeScene.name);

            if (loadOperation == null)
            {
                Debug.LogError("WorldSaveGameManager: сцену " + activeScene.name + " нельзя загрузить — добавь её в Build Settings");
                isLoading = false;
                yield break;
            }

            while (!loadOperation.isDone)
            {
                // ENABLE A LOADING SCREEN & PASS THE LOADING PROGRESS TO A SLIDER/LOADING EFFECT
                // (прогресс: Mathf.Clamp01(loadOperation.progress / 0.9f))
                yield return null;
            }

            // В туториале данные переносятся на игрока ДО перезагрузки сцены — то есть на старого игрока,
            // который тут же уничтожается. Здесь — на нового, после того как у всех объектов сцены прошёл Start.
            yield return null;

            player = FindFirstObjectByType<PlayerManager>();

            if (player != null)
                player.LoadCharacterDataFromCurrentCharacterSaveData(ref currentCharacterSaveData);

            isLoading = false;
            Debug.Log("GAME LOADED: " + fileName);
        }
    }
}

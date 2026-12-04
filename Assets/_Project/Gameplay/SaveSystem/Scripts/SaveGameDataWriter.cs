using System;
using System.IO;
using UnityEngine;

namespace SG {
    // EP122–123: запись данных персонажа в JSON-файл и чтение обратно
    public class SaveGameDataWriter
    {
        public string saveDataDirectoryPath = "";
        public string dataSaveFileName = "";

        string SavePath => Path.Combine(saveDataDirectoryPath, dataSaveFileName);

        // Before we create a new save file, we must check to see if one of this character slot already exists (max 10 character slots)
        public bool CheckIfSaveFileExists()
        {
            return File.Exists(SavePath);
        }

        // Used to delete character save files
        public void DeleteSaveFile()
        {
            if (CheckIfSaveFileExists())
                File.Delete(SavePath);
        }

        // Used to create a save file upon starting a new game
        public void WriteCharacterDataToSaveFile(CharacterSaveData characterData)
        {
            // Creates a path to save our file
            string savePath = SavePath;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath));
                Debug.Log("SAVE PATH = " + savePath);

                // Serialize the C# game data object to json
                string dataToStore = JsonUtility.ToJson(characterData, true);

                // Write the file to our system
                using (FileStream stream = new FileStream(savePath, FileMode.Create))
                {
                    using (StreamWriter fileWriter = new StreamWriter(stream))
                    {
                        fileWriter.Write(dataToStore);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("Error whilst trying to save data, game could not be saved: " + savePath + "\n" + ex);
            }
        }

        // Used to load a save file upon loading a previous game
        public CharacterSaveData LoadCharacterDataFromJson()
        {
            string savePath = SavePath;
            CharacterSaveData loadedSaveData = null;

            if (File.Exists(savePath))
            {
                try
                {
                    string saveDataToLoad = "";

                    using (FileStream stream = new FileStream(savePath, FileMode.Open))
                    {
                        using (StreamReader reader = new StreamReader(stream))
                        {
                            saveDataToLoad = reader.ReadToEnd();
                        }
                    }

                    // Deserialize the data from json back to unity
                    loadedSaveData = JsonUtility.FromJson<CharacterSaveData>(saveDataToLoad);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(ex.Message);
                }
            }
            else
            {
                Debug.Log("SAVE FILE DOES NOT EXIST: " + savePath);
            }

            return loadedSaveData;
        }
    }
}

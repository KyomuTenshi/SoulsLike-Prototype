using System.Linq;
using AshenMenu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SG {
    // Tools/SoulsLike/Create Level Loading Screen — копирует экран загрузки из главного меню в префаб
    // Gameplay/Levels/Resources/Level Loading Screen (свой Canvas поверх всего). Его показывает LevelFader
    // при переходах через LevelPortal. Главное меню не меняется.
    public static class LevelLoadingScreenBuilder
    {
        const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        const string PrefabPath = "Assets/_Project/Gameplay/Levels/Resources/Level Loading Screen.prefab";

        [UnityEditor.MenuItem("Tools/SoulsLike/Create Level Loading Screen")]
        public static void Create()
        {
            Scene menu = SceneManager.GetSceneByPath(MenuScene);
            bool wasLoaded = menu.isLoaded;
            if (!wasLoaded) menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Additive);
            try
            {
                LoadingScreen source = menu.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<LoadingScreen>(true)).FirstOrDefault();
                if (source == null) { Debug.LogError("[Levels] В главном меню нет LoadingScreen"); return; }
                Canvas srcCanvas = source.GetComponentInParent<Canvas>(true);

                GameObject root = new GameObject("Level Loading Screen", typeof(RectTransform));
                Canvas canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 300;
                CanvasScaler scaler = root.AddComponent<CanvasScaler>();
                CanvasScaler srcScaler = srcCanvas != null ? srcCanvas.GetComponent<CanvasScaler>() : null;
                if (srcScaler != null) EditorUtility.CopySerialized(srcScaler, scaler);
                else
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.matchWidthOrHeight = 0.5f;
                }

                GameObject copy = Object.Instantiate(source.gameObject, root.transform, false);
                copy.name = source.gameObject.name;
                copy.SetActive(true);
                LoadingScreen ls = copy.GetComponent<LoadingScreen>();
                ls.minimumDuration = 2.5f; // переход по уровню короче, чем загрузка из меню

                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Object.DestroyImmediate(root);
                Debug.Log("[Levels] Экран загрузки для переходов: " + PrefabPath);
            }
            finally
            {
                if (!wasLoaded) EditorSceneManager.CloseScene(menu, true);
            }
        }
    }
}

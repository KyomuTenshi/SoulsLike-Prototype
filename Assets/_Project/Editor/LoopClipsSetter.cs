using UnityEditor;
using UnityEngine;

namespace SG
{
    // Включает Loop Time у всех клипов, в имени которых есть "Loop",
    // во всех моделях внутри Assets/_ThirdParty/Animation.
    public static class LoopClipsSetter
    {
        private const string SearchFolder = "Assets/_ThirdParty/Animation";
        private const string LoopMarker = "Loop";

        [MenuItem("Tools/Animation/Enable Loop Time on *Loop Clips")]
        private static void EnableLoopTime()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { SearchFolder });

            int changedClips = 0;
            int changedModels = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (AssetImporter.GetAtPath(path) is not ModelImporter importer || !importer.importAnimation)
                    continue;

                // Если клипы ещё не настраивались вручную — берём клипы по умолчанию из FBX.
                ModelImporterClipAnimation[] clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0)
                    clips = importer.defaultClipAnimations;

                if (clips == null || clips.Length == 0)
                    continue;

                bool modelChanged = false;

                foreach (ModelImporterClipAnimation clip in clips)
                {
                    if (!clip.name.Contains(LoopMarker) || clip.loopTime)
                        continue;

                    clip.loopTime = true;
                    modelChanged = true;
                    changedClips++;
                }

                if (!modelChanged)
                    continue;

                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                changedModels++;
            }

            Debug.Log($"[LoopClipsSetter] Loop Time включён у {changedClips} клипов в {changedModels} моделях.");
        }
    }
}

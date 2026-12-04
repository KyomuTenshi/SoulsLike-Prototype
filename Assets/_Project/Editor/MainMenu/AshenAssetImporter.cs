using UnityEditor;
using UnityEngine;

namespace AshenMenu.EditorTools
{
    /// <summary>First-import settings for the menu's art and audio (sprites without mipmaps, full-rect meshes, streamed music).</summary>
    public class AshenAssetImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Project/Art/";
        public const string AudioRoot = "Assets/_Project/Audio/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || !assetImporter.importSettingsMissing) return;
            // 3D model textures (Art/Models/...) are not UI sprites: they keep the default texture import
            // (DoubleSidedModelTool sets normal maps, linear data maps, mipmaps)
            if (assetPath.StartsWith(ArtRoot + "Models/")) return;
            Configure((TextureImporter)assetImporter, assetPath);
        }

        public static void Configure(TextureImporter ti, string path)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.sRGBTexture = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            bool tiled = path.Contains("Fog") || path.Contains("Grain");
            ti.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot) || !assetImporter.importSettingsMissing) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            if (assetPath.Contains("/Music/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
            }
            ai.defaultSampleSettings = s;
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace PipHop.EditorTools
{
    /// <summary>
    /// Import settings for the game art, applied automatically so that no .meta file has to be edited by hand:
    /// original pixel sizes, straight-alpha edges without dark fringes, world paintings without mip maps.
    /// </summary>
    public sealed class PipHopArtImporter : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/Resources/Art/";

        public override uint GetVersion() { return 3; }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder)) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool world = name.StartsWith("world-"), shape = name.StartsWith("ui-") || name.StartsWith("icon-");
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = world ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = !world;
            importer.mipmapEnabled = !world && !shape;
            importer.streamingMipmaps = false;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            // Paintings are large and photographic: compress them well. Sprites and UI shapes have hard edges
            // and gradients that block compression damages, and they are small.
            importer.textureCompression = world ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }

        [MenuItem("PipHop/Setup/Reimport Art")]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset("Assets/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}

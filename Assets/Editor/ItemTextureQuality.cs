using UnityEditor;
using UnityEngine;

// Одинаковые настройки сглаживания для текущих и новых предметов.
public sealed class ItemTextureQuality : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Art/Items/", System.StringComparison.Ordinal))
            Configure((TextureImporter)assetImporter);
    }

    private static void Configure(TextureImporter importer)
    {
        importer.filterMode = FilterMode.Trilinear;
        importer.mipmapEnabled = true;
        importer.isReadable = false;
        importer.ignoreMipmapLimit = true;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.compressionQuality = 100;
    }

    public static void Apply()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Items" }))
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (importer == null) continue;
            bool changed = importer.filterMode != FilterMode.Trilinear || !importer.mipmapEnabled ||
                !importer.ignoreMipmapLimit || importer.textureCompression != TextureImporterCompression.CompressedHQ || importer.compressionQuality != 100;
            if (!changed) continue;
            Configure(importer);
            importer.SaveAndReimport();
        }
    }
}

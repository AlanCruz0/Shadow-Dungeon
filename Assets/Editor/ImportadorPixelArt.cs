using UnityEditor;
using UnityEngine;

// Configura como pixel art (16 px por unidad, sin filtro) las imágenes nuevas de Assets/Sprites
public class ImportadorPixelArt : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites")) return;

        TextureImporter importador = (TextureImporter)assetImporter;
        if (!importador.importSettingsMissing) return;

        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.mipmapEnabled = false;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
    }
}

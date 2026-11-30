using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the dialogue portraits (Assets/_Project/Resources/Portraits/&lt;first name&gt;.png, e.g. Wren.png;
/// 128 x 128 px pixel art from PixelLab, facing left): a single Sprite, point filter, uncompressed, no mipmaps, pivot at
/// the bottom centre. Applied automatically whenever a portrait is added or re-imported; DialoguePanel loads them by name.
/// The full PixelLab sheets (four takes each) are kept in Art/Characters/Source/&lt;Name&gt;_Portraits.png.
/// </summary>
public class PortraitImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith("Assets/_Project/Resources/Portraits/")) return;
        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.isReadable = true; // DialoguePanel draws the sticker outline from its pixels
        ti.spritePixelsPerUnit = 32f;
        TextureImporterSettings s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        s.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(s);
    }
}

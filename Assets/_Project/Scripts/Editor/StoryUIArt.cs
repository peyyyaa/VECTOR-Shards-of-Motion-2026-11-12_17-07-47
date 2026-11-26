using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Art for the story UI (dialogue box, "!" markers, banners, toasts), made on demand by the UI builders into
/// Art/UI/Story. Two kinds:
///   Cut from Humble Paper UI (Assets/ThirdParty/HumblePaperUI; licence: use and modify OK, no redistribution, so the
///   repository must stay private), shown at 2x (50 PPU against the canvas's 100: 1 art pixel = 2 canvas pixels):
///     Paper_Card   - the dialogue box's front sheet (an upright card with rounded corners), 9-sliced (24 px borders):
///                    also the goal note, story toasts and player cards.
///     Banner       - the curved ribbon with green chevron tails: room titles.
///   Drawn in code (32 PPU world sprite):
///     Bang         - a parchment speech bubble with a red "!" (over villagers with something new to say).
/// Re-run with Tools > Shards of Motion > UI Kit > 3. Build Story UI Art (the builders make missing pieces themselves).
/// </summary>
public static class StoryUIArt
{
    public const string Folder = "Assets/_Project/Art/UI/Story";
    private const string Humble = "Assets/ThirdParty/HumblePaperUI";
    private const float UiPixelsPerUnit = 50f; // canvas reference 100 px/unit -> 1 art px = 2 canvas px

    public static Sprite Get(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

    [MenuItem("Tools/Shards of Motion/UI Kit/3. Build Story UI Art")]
    public static void BuildAll() { if (Ensure(true)) Debug.Log("Story UI art drawn into " + Folder + "."); }

    /// <summary>Makes every piece (all when 'redraw', else only missing ones). False if a Humble source file is missing.</summary>
    public static bool Ensure(bool redraw = false)
    {
        Directory.CreateDirectory(Folder);
        bool ok = true;
        if (redraw || Get("Paper_Card") == null)
            ok &= Cut("Paper/7 Dialogue Box/1.png", "Paper_Card", 16, 48, 639, 175, new Vector4(24, 24, 24, 24));
        if (redraw || Get("Banner") == null)
            ok &= Cut("Content/10 Banners & Headers/Plain/1.png", "Banner", 0, 16, 575, 159, Vector4.zero);
        if (redraw || Get("Bang") == null)
        {
            var (px, w, h) = Bang();
            Save("Bang", px, w, h, 32f, new Vector2(0.5f, 0f), Vector4.zero);
        }
        return ok;
    }

    // A rectangle (inclusive, top-left origin) of a Humble sheet, read from the file itself (its import settings stay as they are).
    private static bool Cut(string sheet, string name, int x0, int y0, int x1, int y1, Vector4 border)
    {
        string path = $"{Humble}/{sheet}";
        if (!File.Exists(path)) { Debug.LogError("Story UI art: missing " + path + " (Humble Paper UI)."); return false; }
        Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        src.LoadImage(File.ReadAllBytes(path));
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        Color32[] all = src.GetPixels32(), px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = all[(src.height - 1 - (y1 - y)) * src.width + x0 + x];
        Object.DestroyImmediate(src);
        Save(name, px, w, h, UiPixelsPerUnit, new Vector2(0.5f, 0.5f), border);
        return true;
    }

    // 14 x 16: a parchment speech bubble with a red "!" and a tail at the bottom (pivot: the tail's tip).
    private static (Color32[], int, int) Bang()
    {
        int w = 14, h = 16;
        Color32 O = new Color32(60, 40, 28, 255), P = new Color32(244, 232, 205, 255), S = new Color32(214, 196, 160, 255),
                R = new Color32(196, 52, 40, 255), C = new Color32(0, 0, 0, 0);
        string[] rows = // top row first: O outline, P paper, S paper shade, R red
        {
            "..OOOOOOOOOO..",
            ".OPPPPPPPPPPO.",
            "OPPPPPRRPPPPPO",
            "OPPPPPRRPPPPPO",
            "OPPPPPRRPPPPPO",
            "OPPPPPRRPPPPPO",
            "OPPPPPRRPPPPPO",
            "OPPPPPPPPPPPPO",
            "OPPPPPRRPPPPPO",
            "OPPPPPRRPPPPPO",
            "OSPPPPPPPPPPSO",
            ".OSSSSSSSSSSO.",
            "..OOOOSSOOOO..",
            "......OSO.....",
            "......OO......",
            "......O.......",
        };
        Color32[] p = new Color32[w * h];
        for (int r = 0; r < h; r++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[r][x];
                p[(h - 1 - r) * w + x] = ch == 'O' ? O : ch == 'P' ? P : ch == 'S' ? S : ch == 'R' ? R : C;
            }
        return (p, w, h);
    }

    private static void Save(string name, Color32[] pixels, int w, int h, float ppu, Vector2 pivot, Vector4 border)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        TextureImporterSettings s = new TextureImporterSettings();
        importer.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = pivot;
        s.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(s);
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Shards of Motion > Map > Draw Region Map.
/// 1. Creates the Region 1 map data (Assets/_Project/Data/Map/Region1_Map.asset) the first time: the 8 rooms in path order
///    (names, 3 shards each, the two machine parts, main journal entries, marker positions) and the two locked regions.
///    On later runs it keeps your edits and only fills journal entries that are still empty (new rooms' entries).
/// 2. Draws the map art and its icons with MapPainter into Assets/_Project/Art/Map.
/// The map screen itself (MapPanel) is part of UI_Canvas: Create UI Prefabs builds it with BuildPanel below.
/// After moving markers or changing label sides in the asset: run Draw Region Map, then Create UI Prefabs.
/// </summary>
public static class MapTool
{
    private const string DataFolder = "Assets/_Project/Data/Map";
    private const string DataPath = DataFolder + "/Region1_Map.asset";
    private const string ArtFolder = "Assets/_Project/Art/Map";
    private const string JournalFolder = "Assets/_Project/Data/Journal";
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private const int Scale = 3; // map pixels -> canvas pixels (the journal's art pixel = 3 canvas px)

    private static readonly Color32 Ink = MenuUIBuilder.Ink, InkSoft = new Color32(107, 74, 46, 255);

    [MenuItem("Tools/Shards of Motion/Map/Draw Region Map")]
    public static void DrawMenu()
    {
        RegionMapData data = EnsureData();
        Draw(data);
        Selection.activeObject = data;
        Debug.Log($"Map drawn into {ArtFolder}; data in {DataPath}. Run Create UI Prefabs to rebuild the map screen with it.");
    }

    // ------------------------------------------------------------------ data

    public static RegionMapData EnsureData()
    {
        RegionMapData data = AssetDatabase.LoadAssetAtPath<RegionMapData>(DataPath);
        if (data == null)
        {
            Directory.CreateDirectory(DataFolder);
            data = ScriptableObject.CreateInstance<RegionMapData>();
            Region1Defaults(data);
            AssetDatabase.CreateAsset(data, DataPath);
        }
        FillJournals(data);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        return data;
    }

    private static void Region1Defaults(RegionMapData d)
    {
        d.regionId = "Region1";
        d.regionName = "The Shattered Grounds";
        d.mapSize = new Vector2Int(480, 220);
        d.villageName = "Alderbrook";
        d.villagePosition = new Vector2(34f, 52f);
        const RegionMapData.LabelSide B = RegionMapData.LabelSide.Below, R = RegionMapData.LabelSide.Right;
        (string name, Vector2 at, RegionMapData.LabelSide side, string part, string partName)[] rooms =
        {
            ("The First Exchange",    new Vector2(88f, 40f),   B, null, null),
            ("Weight of Things",      new Vector2(150f, 56f),  B, null, null),
            ("Together We Move",      new Vector2(212f, 40f),  B, "R1_Part_Flywheel", "Flywheel"),
            ("Broken Crossing",       new Vector2(266f, 82f),  R, "R1_Part_Counterweight", "Counterweight"),
            ("Long Push",             new Vector2(220f, 122f), B, "R1_Part_Bearing", "Bearing"),
            ("Weight of Cooperation", new Vector2(156f, 134f), B, null, null),
            ("Unstoppable Object",    new Vector2(92f, 170f),  B, null, null),
            ("Heart of the Forest",   new Vector2(200f, 170f), B, null, null),
        };
        d.rooms = new List<RegionMapData.RoomInfo>();
        for (int i = 0; i < rooms.Length; i++)
            d.rooms.Add(new RegionMapData.RoomInfo
            {
                roomObject = $"R1_Room{i + 1:00}", displayName = rooms[i].name, shards = 3,
                partId = rooms[i].part, partName = rooms[i].partName, mapPosition = rooms[i].at, label = rooms[i].side,
            });
        d.lockedRegions = new List<RegionMapData.LockedRegion>
        {
            new RegionMapData.LockedRegion { name = "The Gravity Divide", area = new Rect(342f, 116f, 128f, 94f) },
            new RegionMapData.LockedRegion { name = "The Mechanical Depths", area = new Rect(342f, 12f, 128f, 94f) },
        };
    }

    // A room's main entry is the one titled "<room number> · ..." (Room 1's extra "Float" entry is not its main one).
    private static void FillJournals(RegionMapData d)
    {
        if (!AssetDatabase.IsValidFolder(JournalFolder)) return;
        JournalEntry[] entries = AssetDatabase.FindAssets("t:JournalEntry", new[] { JournalFolder })
            .Select(g => AssetDatabase.LoadAssetAtPath<JournalEntry>(AssetDatabase.GUIDToAssetPath(g))).Where(e => e != null).ToArray();
        for (int i = 0; i < d.rooms.Count; i++)
        {
            if (d.rooms[i].journal != null) continue;
            string prefix = $"R1_{i + 1:00}_";
            d.rooms[i].journal = entries.FirstOrDefault(e => e.name.StartsWith(prefix) && e.title.StartsWith($"{i + 1} "));
        }
    }

    // ------------------------------------------------------------------ art

    public static void Draw(RegionMapData d)
    {
        Directory.CreateDirectory(ArtFolder);
        List<Vector2> rooms = d.rooms.Select(r => r.mapPosition).ToList();
        List<MapPainter.Label> labels = d.rooms.Select(r => new MapPainter.Label { at = r.mapPosition, side = r.label }).ToList();
        List<Rect> fog = d.lockedRegions.Select(l => l.area).ToList();
        Color32[] px = MapPainter.DrawMap(d.mapSize.x, d.mapSize.y, d.villagePosition, rooms, labels, fog);
        d.mapArt = Save($"Map_{d.regionId}", px, d.mapSize.x, d.mapSize.y);

        Save("Map_Marker", MapPainter.DrawMarker(out int w, out int h), w, h);
        Save("Map_Shard", MapPainter.DrawShard(out w, out h), w, h);
        Save("Map_Part", MapPainter.DrawPart(out w, out h), w, h);
        Save("Map_Check", MapPainter.DrawCheck(out w, out h), w, h);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
    }

    private static Sprite Save(string name, Color32[] pixels, int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        string path = $"{ArtFolder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite ArtSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{name}.png");
    private static Sprite KitSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{name}.png");

    // ------------------------------------------------------------------ the map screen (part of UI_Canvas)

    private const string PaintedPath = ArtFolder + "/Map_Region1_Painted.png";

    /// <summary>Builds the map screen under the canvas (hidden). Called by UIPrefabBuilder.</summary>
    public static MapPanel BuildPanel(Transform canvas)
    {
        RegionMapData data = EnsureData();
        if (data.mapArt == null || ArtSprite("Map_Shard") == null || ArtSprite("Map_Check") == null) Draw(data); // the card's icons
        EnsurePaintedLayout(data);
        return PaperMenuBuilder.Map(canvas, data);
    }

    /// <summary>
    /// The painted map: imports the painting (smooth, uncompressed, no mipmaps) and fills the painting positions, label
    /// offsets, card crops, locked areas and notes from the approved mock-up, where they're still empty. Your edits stay.
    /// </summary>
    public static void EnsurePaintedLayout(RegionMapData d)
    {
        if (AssetImporter.GetAtPath(PaintedPath) is TextureImporter imp)
        {
            bool change = imp.textureType != TextureImporterType.Sprite || imp.filterMode != FilterMode.Bilinear || imp.mipmapEnabled
                          || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.maxTextureSize < 2048;
            if (change)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }
        }
        if (d.paintedArt == null) d.paintedArt = AssetDatabase.LoadAssetAtPath<Sprite>(PaintedPath);
        if (d.paintedArt == null) Debug.LogWarning($"Map: no painting at {PaintedPath}; the map screen will be blank.");

        if (d.villagePaint == Vector2.zero)
        {
            d.villagePaint = new Vector2(215f, 870f);
            d.villageLabelOffset = new Vector2(-20f, -120f);
            d.villageCrop = new Rect(40f, 640f, 260f, 260f);
        }
        (Vector2 at, Vector2 label, Rect crop)[] rooms =
        {
            (new Vector2(470f, 905f), new Vector2(0f, 46f),    new Rect(310f, 790f, 215f, 180f)),
            (new Vector2(520f, 755f), new Vector2(95f, -22f),  new Rect(330f, 625f, 215f, 180f)),
            (new Vector2(690f, 770f), new Vector2(0f, 50f),    new Rect(580f, 600f, 215f, 180f)),
            (new Vector2(905f, 655f), new Vector2(10f, 60f),   new Rect(830f, 560f, 270f, 200f)),
            (new Vector2(640f, 520f), new Vector2(40f, 46f),   new Rect(640f, 380f, 240f, 200f)),
            (new Vector2(480f, 520f), new Vector2(-50f, -44f), new Rect(260f, 400f, 240f, 180f)),
            (new Vector2(380f, 335f), new Vector2(-15f, -46f), new Rect(190f, 230f, 215f, 180f)),
            (new Vector2(450f, 250f), new Vector2(135f, -40f), new Rect(250f, 30f, 430f, 300f)),
        };
        for (int i = 0; i < d.rooms.Count && i < rooms.Length; i++)
        {
            RegionMapData.RoomInfo r = d.rooms[i];
            if (r.paintPosition != Vector2.zero) continue;
            r.paintPosition = rooms[i].at;
            r.labelOffset = rooms[i].label;
            r.cardCrop = rooms[i].crop;
        }
        (Rect area, Vector2 label)[] locked =
        {
            (new Rect(1150f, 30f, 427f, 450f), new Vector2(1330f, 230f)),   // The Gravity Divide (top right)
            (new Rect(1150f, 500f, 427f, 470f), new Vector2(1330f, 700f)),  // The Mechanical Depths (bottom right)
        };
        for (int i = 0; i < d.lockedRegions.Count && i < locked.Length; i++)
        {
            if (d.lockedRegions[i].paintArea.width > 0f) continue;
            d.lockedRegions[i].paintArea = locked[i].area;
            d.lockedRegions[i].labelPaint = locked[i].label;
        }
        if (d.notes == null || d.notes.Count == 0)
            d.notes = new List<RegionMapData.MapNote>
            {
                new RegionMapData.MapNote { text = "mind the current!", paintPosition = new Vector2(1000f, 860f), angle = -8f },
                new RegionMapData.MapNote { text = "the great tree?", paintPosition = new Vector2(600f, 140f), angle = -3f, centred = true, faint = true },
            };
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
    }
}

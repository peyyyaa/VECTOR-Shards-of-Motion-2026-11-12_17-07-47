using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Shards of Motion > Story > Capture Room Memories (with Region1_ShatteredGrounds open): takes one "photo" of
/// every room on the region map for the end-of-region cards' polaroids (RegionFinale / StoryCardView). For each room it
/// puts the two player prefabs at the room's entry points, renders the whole room through a copy of the scene's Main
/// Camera (same renderer and settings) at 640 x 360 (the room's own pixel scale: 32 px per metre), and saves it to
/// Assets/_Project/Resources/Memories/&lt;room object&gt;.png (bilinear, so it reads as a soft photo when scaled down).
/// The stand-in players and the camera are removed again; nothing in the scene is changed (no need to save it).
/// Re-run it whenever a room's look changes. A room without a capture falls back to its crop of the painted map.
/// </summary>
public static class MemoryCapture
{
    private const string Folder = "Assets/_Project/Resources/Memories";
    private const int Width = 640, Height = 360;

    [MenuItem("Tools/Shards of Motion/Story/Capture Room Memories")]
    public static void Capture()
    {
        Camera main = Camera.main;
        LocalCoopSpawner spawner = Object.FindFirstObjectByType<LocalCoopSpawner>();
        Room[] rooms = Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (main == null || rooms.Length == 0)
        {
            Debug.LogError("Memories: open the Region1_ShatteredGrounds scene first (needs its Main Camera and rooms). Nothing was captured.");
            return;
        }
        RegionMapData map = MapTool.EnsureData();
        GameObject p1 = null, p2 = null;
        if (spawner != null)
        {
            SerializedObject so = new SerializedObject(spawner);
            p1 = so.FindProperty("player1Prefab").objectReferenceValue as GameObject;
            p2 = so.FindProperty("player2Prefab").objectReferenceValue as GameObject;
        }
        Directory.CreateDirectory(Folder);

        GameObject camGo = Object.Instantiate(main.gameObject);
        camGo.hideFlags = HideFlags.HideAndDontSave;
        foreach (MonoBehaviour mb in camGo.GetComponents<MonoBehaviour>()) // keep the camera and its render settings only
            if (!(mb is UnityEngine.Rendering.Universal.UniversalAdditionalCameraData)) Object.DestroyImmediate(mb);
        foreach (AudioListener l in camGo.GetComponents<AudioListener>()) Object.DestroyImmediate(l);
        Camera cam = camGo.GetComponent<Camera>();
        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        Texture2D read = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        int saved = 0;
        try
        {
            foreach (RegionMapData.RoomInfo info in map.rooms)
            {
                Room room = System.Array.Find(rooms, r => r.name == info.roomObject);
                if (room == null) { Debug.LogWarning("Memories: no room named " + info.roomObject + " in the scene; skipped."); continue; }
                bool wasActive = room.gameObject.activeSelf;
                room.gameObject.SetActive(true);
                GameObject a = StandIn(p1, room.Player1Entry), b = StandIn(p2, room.Player2Entry);
                try
                {
                    cam.orthographic = true;
                    cam.orthographicSize = room.Size.y / 2f;
                    cam.aspect = (float)Width / Height;
                    cam.transform.position = new Vector3(room.Center.x, room.Center.y, main.transform.position.z);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    read.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes($"{Folder}/{info.roomObject}.png", read.EncodeToPNG());
                    saved++;
                }
                finally
                {
                    if (a != null) Object.DestroyImmediate(a);
                    if (b != null) Object.DestroyImmediate(b);
                    room.gameObject.SetActive(wasActive);
                }
            }
        }
        finally
        {
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(read);
        }

        AssetDatabase.Refresh();
        foreach (string f in Directory.GetFiles(Folder, "*.png"))
        {
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/'));
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        Debug.Log($"Memories: {saved} room photos saved to {Folder}. They show on the end-of-region cards.");
    }

    // A player prefab standing at a room's entry point, for the photo only (removed right after).
    private static GameObject StandIn(GameObject prefab, Transform at)
    {
        if (prefab == null || at == null) return null;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.transform.position = at.position;
        return go;
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A little pencil doodle in the margin beside Wren's notes (part of the Motion Journal): a beetle, a fern sprig,
/// or the two players leaning on a crate. Pencil lines (SketchGraphic) with a dab of watercolour (SketchTextures.Wash),
/// plus an optional handwritten caption. Purely decorative: it makes the page feel like someone's notebook.
/// The page chooses the kind (JournalPage.doodle); Auto alternates fern / beetle from page to page.
/// Built by Tools > Shards of Motion > Create UI Prefabs; draws in its own RectTransform (centre = origin).
/// </summary>
public class JournalDoodle : MonoBehaviour
{
    public enum Kind { Auto, None, Beetle, Fern, Players }

    [SerializeField] private SketchGraphic lines;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private float scale = 1.35f;

    private static readonly Color Graphite = new Color32(72, 64, 56, 255);
    private readonly List<GameObject> washes = new List<GameObject>();

    /// <summary>Draws the doodle for a page (Auto: page index picks one). Hidden for None.</summary>
    public void Draw(Kind kind, string note, int page)
    {
        if (kind == Kind.Auto) kind = page % 2 == 0 ? Kind.Fern : Kind.Beetle;
        foreach (GameObject g in washes) if (g != null) Destroy(g);
        washes.Clear();
        gameObject.SetActive(kind != Kind.None);
        if (kind == Kind.None) return;

        lines.Clear(17 + page);
        if (kind == Kind.Beetle) Beetle();
        else if (kind == Kind.Fern) Fern();
        else Players();

        bool hasNote = !string.IsNullOrWhiteSpace(note);
        caption.gameObject.SetActive(hasNote);
        if (hasNote) caption.text = note;
    }

    private Vector2 P(float x, float y) => new Vector2(x, y) * scale;

    private void Beetle()
    {
        Wash(P(0, 0), P(40, 54), 0f, new Color32(60, 140, 110, 120));
        lines.Loop(P(0, 0), P(20, 27), Graphite, 1.7f);
        lines.Line(P(0, 22), P(0, -25), Graphite, 1.2f, 0.3f, 1, 0.65f, 0f);
        lines.Loop(P(0, 34), P(10, 8), Graphite, 1.6f);
        for (int s = -1; s <= 1; s += 2)
        {
            lines.Curve(P(s * 4, 40), P(s * 10, 58), P(s * 20, 60), Graphite, 1.2f, 0f);
            foreach (float k in new[] { -14f, 0f, 14f })
                lines.Line(P(s * 18, k), P(s * 32, k - 8), Graphite, 1.3f, 0.2f, 1, 0.7f, 0f);
        }
    }

    private void Fern()
    {
        List<Vector2> stem = new List<Vector2>();
        for (int t = 0; t <= 96; t += 6) stem.Add(P(6f * Mathf.Sin(t / 9f), -48f + t));
        lines.Polyline(stem, Graphite, 1.7f, 0.85f, 0.2f);
        for (int i = 2; i < stem.Count - 1; i += 2)
        {
            Vector2 at = stem[i];
            float len = (26f - i * 1.2f) * scale;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 tip = at + new Vector2(s * len, len * 0.45f);
                float ang = Mathf.Atan2(tip.y - at.y, tip.x - at.x) * Mathf.Rad2Deg;
                Wash((at + tip) * 0.5f, new Vector2(len * 1.05f, len * 0.42f), ang, new Color32(110, 150, 90, 130));
                lines.Line(at, tip, Graphite, 1.3f, 0.5f, 1, 0.7f, 1f);
            }
        }
    }

    // The two of them leaning on a small crate (P1 orange, P2 teal), with strain lines.
    private void Players()
    {
        float dy = 20f;
        lines.Line(P(-70, -58 + dy), P(70, -58 + dy), Graphite, 1.4f, 0.8f, 1, 0.7f, 2f);
        Wash(P(37, -37 + dy), P(42, 42), 0f, new Color32(190, 140, 80, 110));
        lines.Line(P(16, -16 + dy), P(58, -16 + dy), Graphite, 1.6f, 0.6f, 1, 0.8f, 1f);
        lines.Line(P(58, -16 + dy), P(58, -58 + dy), Graphite, 1.6f, 0.6f, 1, 0.8f, 1f);
        lines.Line(P(16, -16 + dy), P(16, -58 + dy), Graphite, 1.6f, 0.6f, 1, 0.8f, 1f);
        Color32[] heads = { new Color32(196, 100, 28, 255), new Color32(32, 128, 150, 255) };
        for (int k = 0; k < 2; k++)
        {
            float px = k == 0 ? -4f : -36f;
            Vector2 head = new Vector2(px - 8f, -(12f + 3f * k) + dy);
            Wash(P(head.x, head.y), P(13, 13), 0f, new Color32(heads[k].r, heads[k].g, heads[k].b, 110));
            lines.Loop(P(head.x, head.y), P(6, 6), Graphite, 1.4f);
            lines.Line(P(head.x + 3, head.y - 6), P(px + 10, -38 + dy), Graphite, 1.5f, 0.4f, 1, 0.8f, 0f);   // leaning body
            lines.Line(P(px + 10, -38 + dy), P(px - 6, -58 + dy), Graphite, 1.5f, 0.4f, 1, 0.8f, 0f);          // back leg
            lines.Line(P(px + 10, -38 + dy), P(px + 8, -58 + dy), Graphite, 1.5f, 0.4f, 1, 0.8f, 0f);          // front leg
            float reach = k == 0 ? 16f : -12f;
            lines.Line(P(head.x + 6, head.y - 12), P(reach, -24 + dy), Graphite, 1.4f, 0.3f, 1, 0.8f, 0f);   // arms
        }
        for (int j = 0; j < 3; j++)
            lines.Line(P(64 + j * 4, -(22 + j * 9) + dy), P(74 + j * 5, -(20 + j * 9) + dy), Graphite, 1.2f, 0.2f, 1, 0.55f, 0f);
    }

    private void Wash(Vector2 center, Vector2 size, float angle, Color32 color)
    {
        GameObject go = new GameObject("Wash", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.transform.SetSiblingIndex(0); // under the pencil lines
        RectTransform rt = (RectTransform)go.transform;
        rt.anchoredPosition = center;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        RawImage img = go.AddComponent<RawImage>();
        img.texture = SketchTextures.Wash;
        img.color = color;
        img.raycastTarget = false;
        washes.Add(go);
    }

#if UNITY_EDITOR
    public void EditorSetup(SketchGraphic sketch, TMP_Text note) { lines = sketch; caption = note; }
#endif
}

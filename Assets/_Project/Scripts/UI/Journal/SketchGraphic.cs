using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A UI graphic that draws pencil strokes: slightly wobbly, uneven in width, two passes like a quick sketch,
/// anti-aliased (SketchTextures.Pencil). Used by the Motion Journal for force sketches, arrows, circles and doodles.
/// Coordinates are local to this RectTransform (canvas pixels, pivot = origin).
///
/// Reveal (0..1) draws only that fraction of the total stroke length, in the order strokes were added,
/// so a sketch can "draw itself" (arrows growing out of an object).
/// The wobble comes from a seeded random generator: the same calls give the same drawing every time.
/// Add it to an empty RectTransform; turn Raycast Target off (it's decoration).
/// Needs a CanvasRenderer to show (added automatically by the attribute below).
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class SketchGraphic : MaskableGraphic
{
    private struct Stroke { public Vector2[] pts; public float[] widths; public Color32 color; public float length; }

    private readonly List<Stroke> strokes = new List<Stroke>();
    private float reveal = 1f;
    private float total;
    private System.Random rng = new System.Random(1);

    public override Texture mainTexture => SketchTextures.Pencil;

    /// <summary>How much of the drawing is shown, 0..1 (by stroke length, in drawing order).</summary>
    public float Reveal
    {
        get => reveal;
        set { float v = Mathf.Clamp01(value); if (!Mathf.Approximately(v, reveal)) { reveal = v; SetVerticesDirty(); } }
    }

    public void Clear(int seed = 1)
    {
        strokes.Clear();
        total = 0f;
        rng = new System.Random(seed);
        SetVerticesDirty();
    }

    // ------------------------------------------------------------------ drawing calls

    /// <summary>A hand-drawn straight line: wobbles by 'wobble' px, slight over/undershoot, 'passes' strokes.</summary>
    public void Line(Vector2 a, Vector2 b, Color color, float width = 2.2f, float wobble = 1.2f, int passes = 2, float alpha = 0.85f, float overshoot = 3f)
    {
        float len = Vector2.Distance(a, b);
        if (len < 0.01f) return;
        Vector2 u = (b - a) / len, n = new Vector2(-u.y, u.x);
        for (int k = 0; k < passes; k++)
        {
            Noise wob = new Noise(rng), wid = new Noise(rng);
            float o0 = Range(-overshoot, 1f), o1 = Range(-1f, overshoot);
            int steps = Mathf.Max(6, Mathf.CeilToInt(len / 7f));
            Vector2[] pts = new Vector2[steps + 1];
            float[] ws = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, s = -o0 + (len + o0 + o1) * t;
                float off = wob.At(t) * wobble * (k == 0 ? 1f : 1.3f) + k * 0.8f;
                pts[i] = a + u * s + n * off;
                ws[i] = Mathf.Max(1f, width * (0.8f + 0.3f * wid.At(t)) * (k == 0 ? 1f : 0.8f));
            }
            Add(pts, ws, Fade(color, alpha * (k == 0 ? 1f : 0.55f)));
        }
    }

    /// <summary>A free polyline (one pass, light jitter), e.g. a doodle's outline.</summary>
    public void Polyline(IList<Vector2> points, Color color, float width = 1.8f, float alpha = 0.85f, float jitter = 0.5f)
    {
        if (points.Count < 2) return;
        Noise wid = new Noise(rng);
        Vector2[] pts = new Vector2[points.Count];
        float[] ws = new float[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            pts[i] = points[i] + new Vector2(Range(-jitter, jitter), Range(-jitter, jitter));
            ws[i] = Mathf.Max(1f, width * (0.8f + 0.3f * wid.At(i / (float)points.Count)));
        }
        Add(pts, ws, Fade(color, alpha));
    }

    /// <summary>A coloured-pencil force arrow from 'from' to 'to' with a two-stroke head.</summary>
    public void Arrow(Vector2 from, Vector2 to, Color color, float width = 3.4f, float head = 15f)
    {
        Line(from, to, color, width, 1f, 2, 0.9f, 2f);
        Head(to, to - from, color, width, head);
    }

    /// <summary>An arrow head at 'tip' pointing along 'dir'.</summary>
    public void Head(Vector2 tip, Vector2 dir, Color color, float width, float size)
    {
        float ang = Mathf.Atan2(dir.y, dir.x);
        for (int s = -1; s <= 1; s += 2)
        {
            float a = ang + Mathf.PI + s * Mathf.Deg2Rad * Range(24f, 30f);
            Line(tip, tip + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size, color, width, 0.4f, 1, 0.9f, 1f);
        }
    }

    public void Dashed(Vector2 a, Vector2 b, Color color, float width = 1.8f, float dash = 7f, float gap = 6f)
    {
        float len = Vector2.Distance(a, b);
        if (len < 0.01f) return;
        Vector2 u = (b - a) / len;
        for (float s = 0f; s < len; s += dash + gap)
            Line(a + u * s, a + u * Mathf.Min(len, s + dash), color, width, 0.3f, 1, 0.6f, 0f);
    }

    /// <summary>A curved pointer (quadratic curve through 'control'), optionally with an arrow head at the end.</summary>
    public void Curve(Vector2 from, Vector2 control, Vector2 to, Color color, float width = 1.7f, float head = 10f)
    {
        Vector2[] pts = new Vector2[21];
        for (int i = 0; i <= 20; i++)
        {
            float t = i / 20f;
            pts[i] = (1 - t) * (1 - t) * from + 2 * (1 - t) * t * control + t * t * to;
        }
        Polyline(pts, color, width, 0.8f, 0.4f);
        if (head > 0f) Head(to, to - pts[17], color, width, head);
    }

    /// <summary>A quick circle around something: an ellipse that overshoots its start, like circling a word.</summary>
    public void Loop(Vector2 center, Vector2 radii, Color color, float width = 1.8f, float alpha = 0.8f)
    {
        float a0 = Range(0f, 6.28f);
        Vector2[] pts = new Vector2[47];
        for (int i = 0; i < pts.Length; i++)
        {
            float t = a0 + i / 40f * Mathf.PI * 2f, k = 1f + 0.06f * Mathf.Sin(t * 2f + 1f) + i * 0.002f;
            pts[i] = center + new Vector2(radii.x * k * Mathf.Cos(t), radii.y * k * Mathf.Sin(t));
        }
        Polyline(pts, color, width, alpha, 0.3f);
    }

    /// <summary>Ground hatching: short slanted strokes under a line from x0 to x1 at height y.</summary>
    public void Hatch(float x0, float x1, float y, Color color, float step = 10f, float length = 12f)
    {
        for (float x = x0; x < x1; x += step + Range(-2f, 2f))
            Line(new Vector2(x, y), new Vector2(x - length * 0.7f, y - length), color, 1.3f, 0.3f, 1, 0.45f, 1f);
    }

    // ------------------------------------------------------------------ mesh

    private void Add(Vector2[] pts, float[] widths, Color32 color)
    {
        float len = 0f;
        for (int i = 1; i < pts.Length; i++) len += Vector2.Distance(pts[i - 1], pts[i]);
        strokes.Add(new Stroke { pts = pts, widths = widths, color = color, length = len });
        total += len;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float budget = reveal * total;
        foreach (Stroke s in strokes)
        {
            if (budget <= 0f) break;
            int start = vh.currentVertCount;
            float used = 0f;
            int last = s.pts.Length - 1;
            Vector2 end = s.pts[last];
            for (int i = 1; i < s.pts.Length; i++) // find where the revealed part of this stroke ends
            {
                float seg = Vector2.Distance(s.pts[i - 1], s.pts[i]);
                if (used + seg >= budget) { last = i; end = Vector2.Lerp(s.pts[i - 1], s.pts[i], (budget - used) / Mathf.Max(seg, 0.0001f)); break; }
                used += seg;
            }
            budget -= s.length;
            Color32 col = (Color)s.color * color; // the Graphic's own colour tints the whole sketch

            for (int i = 0; i <= last; i++)
            {
                Vector2 p = i == last ? end : s.pts[i];
                Vector2 prev = i > 0 ? s.pts[i - 1] : p, next = i < last ? s.pts[i + 1] : p;
                if (i == last && last > 0) next = p; // tangent from the previous point
                Vector2 dir = (i == 0 ? s.pts[Mathf.Min(1, s.pts.Length - 1)] - p : next - prev);
                if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
                Vector2 n = new Vector2(-dir.y, dir.x).normalized * (s.widths[i] * 0.5f + 1f); // +1 px for the soft edge
                vh.AddVert(p - n, col, new Vector4(0f, 0f));
                vh.AddVert(p + n, col, new Vector4(0f, 1f));
            }
            for (int i = 0; i < last; i++)
            {
                int v = start + i * 2;
                vh.AddTriangle(v, v + 1, v + 3);
                vh.AddTriangle(v, v + 3, v + 2);
            }
        }
    }

    // ------------------------------------------------------------------ helpers

    private float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    private static Color32 Fade(Color c, float a) { c.a *= a; return c; }

    // Smooth wobble: three sine waves with random frequency, phase and weight (as the mock-up's pencil).
    private struct Noise
    {
        private readonly float f0, f1, f2, p0, p1, p2, m0, m1, m2;
        public Noise(System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            f0 = R(0.5f, 1.6f); f1 = R(0.5f, 1.6f); f2 = R(0.5f, 1.6f);
            p0 = R(0f, 6.28f); p1 = R(0f, 6.28f); p2 = R(0f, 6.28f);
            m0 = R(0.4f, 1f); m1 = R(0.4f, 1f); m2 = R(0.4f, 1f);
        }
        public float At(float t) => (m0 * Mathf.Sin(f0 * t * 6.28f + p0) + m1 * Mathf.Sin(f1 * t * 6.28f + p1) + m2 * Mathf.Sin(f2 * t * 6.28f + p2)) * 0.5f;
    }
}

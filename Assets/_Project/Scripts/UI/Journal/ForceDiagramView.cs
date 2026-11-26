using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws a ForceDiagram (free-body diagram) as a field sketch in Wren's journal: a pencil-drawn object with a
/// watercolour wash, a hatched ground line when something supports it, and one coloured-pencil arrow per force,
/// each labelled in handwriting. Then the conclusion is circled (ΣF = 0, or the net force), and the page's
/// sketch note (JournalPage.sketchNote) is scribbled beside it with an arrow pointing at the object.
///
/// Physics conventions:
///   - Arrows point the way the force acts on the object. Sideways forces start at the object's side (a push at
///     its face, friction along the ground contact); up/down forces start at the centre of mass (the dot).
///   - Lengths are proportional to the force, one scale for all sideways arrows and one for all up/down arrows,
///     so equal forces get equal arrows. If the two scales differ, a note says so (weights are often far
///     larger than the pushes on the same page).
///   - DiagramForce.limit (e.g. static friction's maximum μ·N) is drawn as a dashed extension past the arrow.
///   - ΣF is only written when every force is in newtons and there are at least two; it adds exactly the forces
///     drawn, so it's only as complete as the diagram.
/// Colours follow the game: push orange (P1), pull teal (P2), friction red, weight brown, support green, impulse gold.
/// Animation (unscaled time, works while paused): the object is sketched, then the arrows draw themselves one by one,
/// labels pop in, and finally the conclusion is circled.
/// </summary>
public class ForceDiagramView : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset handFont;
    [SerializeField] private float blockSize = 170f;
    [SerializeField] private float maxArrow = 230f;
    [SerializeField] private float minArrow = 46f;
    [SerializeField] private float sketchTime = 0.35f;
    [SerializeField] private float growTime = 0.3f;
    [SerializeField] private float stagger = 0.16f;

    private static readonly Color Graphite = new Color32(72, 64, 56, 255);
    private static readonly Color Ink = new Color32(34, 40, 40, 255);
    private static readonly Color Soft = new Color32(92, 88, 78, 255);
    private static readonly Color Circle = new Color32(150, 52, 40, 255);

    private class Grow { public SketchGraphic sketch; public RectTransform label; public float delay, duration; }

    private readonly List<GameObject> drawn = new List<GameObject>();
    private readonly List<Grow> grows = new List<Grow>();
    private readonly List<Vector2> taken = new List<Vector2>();
    private Vector2 area;
    private float clock;

    public static Color KindColor(DiagramForce.Kind kind)
    {
        switch (kind)
        {
            case DiagramForce.Kind.Push: return new Color32(176, 100, 36, 255);
            case DiagramForce.Kind.Pull: return new Color32(32, 124, 142, 255);
            case DiagramForce.Kind.Friction: return new Color32(150, 52, 40, 255);
            case DiagramForce.Kind.Weight: return new Color32(122, 82, 46, 255);
            case DiagramForce.Kind.Normal: return new Color32(58, 112, 52, 255);
            default: return new Color32(164, 122, 30, 255);
        }
    }

    /// <summary>Draws the diagram; it starts sketching itself after Delay seconds. Note = the page's sketch note.</summary>
    public void Draw(ForceDiagram diagram, float delay = 0f, string note = null)
    {
        foreach (GameObject g in drawn) if (g != null) Destroy(g);
        drawn.Clear();
        grows.Clear();
        taken.Clear();
        clock = -delay;
        bool show = diagram != null && diagram.show;
        gameObject.SetActive(show);
        if (!show) return;

        area = ((RectTransform)transform).rect.size;
        bool up = false, down = false, left = false, right = false, supported = false;
        float maxX = 0f, maxY = 0f;
        foreach (DiagramForce f in diagram.forces)
        {
            float size = Mathf.Max(Mathf.Abs(f.newtons), f.limit);
            bool sideways = f.direction == DiagramForce.Direction.Left || f.direction == DiagramForce.Direction.Right;
            if (sideways) maxX = Mathf.Max(maxX, size); else maxY = Mathf.Max(maxY, size);
            up |= f.direction == DiagramForce.Direction.Up;
            down |= f.direction == DiagramForce.Direction.Down;
            left |= f.direction == DiagramForce.Direction.Left;
            right |= f.direction == DiagramForce.Direction.Right;
            supported |= f.kind == DiagramForce.Kind.Normal || f.kind == DiagramForce.Kind.Friction;
        }

        // If forces act on one side only, slide the object to the other side so its arrows get the room.
        float half = blockSize * 0.5f, edge = 10f;
        Vector2 center = Vector2.zero;
        if (down && !up) center.y = area.y * 0.5f - half - edge;
        else if (up && !down) center.y = -(area.y * 0.5f - half - edge);
        if (right && !left) center.x = -(area.x * 0.5f - half - edge);
        else if (left && !right) center.x = area.x * 0.5f - half - edge;

        float roomX = ((left && right) || (!left && !right) ? area.x * 0.5f - half : area.x - blockSize - edge * 2f) - 24f;
        float roomY = ((up && down) || (!up && !down) ? area.y * 0.5f - half : area.y - blockSize - edge * 2f) - 30f;
        float scaleX = maxX > 0f ? Mathf.Min(maxArrow, roomX) / maxX : 0f;
        float scaleY = maxY > 0f ? Mathf.Min(maxArrow, roomY) / maxY : 0f;
        bool sameUnits = true; // e.g. a momentum arrow beside a weight: different quantities, no common scale to mention
        foreach (DiagramForce f in diagram.forces) sameUnits &= f.unit == diagram.forces[0].unit;
        bool ownScale = sameUnits && maxX > 0f && maxY > 0f && Mathf.Abs(scaleX / scaleY - 1f) > 0.08f;

        // With forces on one side only, centre the whole group (object + its longest arrow) in the sketch area
        // rather than pushing the object against the edge: the group spans from the object's far side to the arrow tip.
        float longX = Mathf.Max(minArrow, maxX * scaleX), longY = Mathf.Max(minArrow, maxY * scaleY);
        if (right && !left) center.x = -longX * 0.5f;
        else if (left && !right) center.x = longX * 0.5f;
        if (up && !down) center.y = -longY * 0.5f;
        else if (down && !up) center.y = longY * 0.5f;

        SketchObject(diagram, center, half, supported);

        Dictionary<DiagramForce.Direction, int> perSide = new Dictionary<DiagramForce.Direction, int>();
        int index = 0;
        foreach (DiagramForce f in diagram.forces)
        {
            perSide.TryGetValue(f.direction, out int stack);
            perSide[f.direction] = stack + 1;
            Vector2 dir = f.direction == DiagramForce.Direction.Right ? Vector2.right : f.direction == DiagramForce.Direction.Left ? Vector2.left
                        : f.direction == DiagramForce.Direction.Up ? Vector2.up : Vector2.down;
            bool sideways = dir.y == 0f;
            bool friction = f.kind == DiagramForce.Kind.Friction && supported && sideways;
            float scale = sideways ? scaleX : scaleY;
            float length = Mathf.Max(minArrow, Mathf.Abs(f.newtons) * scale);

            Vector2 start;
            if (friction) start = new Vector2(center.x + dir.x * half, center.y - half + 14f + stack * 22f);   // along the ground contact
            else if (sideways) start = center + dir * half + Vector2.up * (stack * 30f);                     // at the object's face
            else start = center + Vector2.right * (stack * 28f);                                             // from the centre of mass
            float through = sideways ? 0f : half;                                                            // up/down arrows cross the object first
            Vector2 tip = start + dir * (through + length);

            Color color = KindColor(f.kind);
            SketchGraphic g = NewSketch("Arrow", 10 + index);
            g.Arrow(start, tip, color);
            bool hasLimit = f.limit > Mathf.Abs(f.newtons) + 0.01f;
            if (hasLimit) g.Dashed(tip, start + dir * (through + Mathf.Max(length, f.limit * scale) + 4f), color);

            string text = $"{f.label}: {Number(f.newtons)} {f.unit}";
            if (hasLimit) text += friction ? $"\n...but it could grip up to {Number(f.limit)} {f.unit}!" : $"\n(it could reach {Number(f.limit)} {f.unit})";
            Color ink = Color.Lerp(color, Color.black, 0.15f);
            float angle = (index % 2 == 0 ? 1.5f : -1.5f);
            RectTransform label;
            float midX = (start.x + tip.x) * 0.5f;
            if (friction) label = Hand(text, 27f, ink, new Vector2(midX, center.y - half - 16f), new Vector2(0.5f, 1f), angle);
            else if (sideways) label = Hand(text, 28f, ink, new Vector2(midX, start.y + (stack % 2 == 0 ? 16f : -16f)), new Vector2(0.5f, stack % 2 == 0 ? 0f : 1f), angle);
            else label = Hand(text, 28f, ink, new Vector2(start.x + 14f, tip.y), new Vector2(0f, dir.y > 0f ? 1f : 0f), angle);
            Mark(label);

            grows.Add(new Grow { sketch = g, label = label, delay = sketchTime * 0.7f + index * stagger, duration = growTime });
            index++;
        }
        float after = sketchTime * 0.7f + index * stagger + growTime;

        string sum = NetForce(diagram);
        if (sum != null)
        {
            RectTransform t = Hand(sum, 34f, Ink, Spot(center, half, up, down, left, right, supported), new Vector2(0.5f, 0.5f), 0f);
            SketchGraphic loop = NewSketch("Circle", 40);
            loop.Loop(t.anchoredPosition, t.sizeDelta * 0.5f + new Vector2(18f, 10f), Circle, 1.9f);
            grows.Add(new Grow { sketch = loop, label = t, delay = after, duration = 0.3f });
            after += 0.2f;
        }

        if (!string.IsNullOrWhiteSpace(note))
        {
            Vector2 at = Spot(center, half, up, down, left, right, supported);
            RectTransform t = Hand(note, 32f, Graphite, at, new Vector2(0.5f, 0.5f), -4f);
            SketchGraphic pen = NewSketch("Note", 41);
            Vector2 size = t.sizeDelta;
            pen.Line(at + new Vector2(-size.x * 0.45f, -size.y * 0.5f), at + new Vector2(size.x * 0.48f, -size.y * 0.5f - 6f), Graphite, 1.6f, 0.8f, 2, 0.7f, 2f);
            // Arrow from the note to the nearest corner of the object.
            Vector2 corner = center + new Vector2(Mathf.Sign(at.x - center.x) * half, Mathf.Sign(at.y - center.y) * half);
            Vector2 from = at + new Vector2(-Mathf.Sign(at.x - center.x) * size.x * 0.5f, 0f);
            if (Mathf.Abs(at.x - center.x) < half) from = at + new Vector2(0f, -Mathf.Sign(at.y - center.y) * size.y * 0.6f);
            Vector2 to = Vector2.MoveTowards(corner, from, 10f);
            Vector2 control = new Vector2(to.x, from.y);
            pen.Curve(from, control, to, Graphite, 1.6f, 10f);
            grows.Add(new Grow { sketch = pen, label = t, delay = after, duration = 0.35f });
        }

        if (ownScale)
        {
            RectTransform t = Hand("(up & down arrows drawn to their own scale)", 22f, Soft,
                new Vector2(area.x * 0.5f - 6f, -area.y * 0.5f + 4f), new Vector2(1f, 0f), -1f);
            grows.Add(new Grow { label = t, delay = after, duration = 0.2f });
        }
        Animate();
    }

    // The object: watercolour wash, pencil outline with two planks and a brace, the centre-of-mass dot,
    // its label in the corner; a hatched ground line under it if something supports it.
    private void SketchObject(ForceDiagram diagram, Vector2 c, float half, bool supported)
    {
        GameObject washGo = new GameObject("Wash", typeof(RectTransform));
        washGo.transform.SetParent(transform, false);
        drawn.Add(washGo);
        RectTransform wr = (RectTransform)washGo.transform;
        wr.anchoredPosition = c;
        wr.sizeDelta = new Vector2(blockSize + 8f, blockSize + 8f);
        RawImage wash = washGo.AddComponent<RawImage>();
        wash.texture = SketchTextures.Wash;
        wash.color = new Color32(196, 146, 84, 150);
        wash.raycastTarget = false;

        SketchGraphic s = NewSketch("Object", 3);
        if (supported)
        {
            float y = c.y - half;
            s.Line(new Vector2(-area.x * 0.5f + 8f, y), new Vector2(area.x * 0.5f - 8f, y), Graphite, 2f, 1.4f);
            s.Hatch(-area.x * 0.5f + 18f, area.x * 0.5f - 12f, y - 3f, Graphite);
        }
        Vector2 tl = c + new Vector2(-half, half), tr = c + new Vector2(half, half), br = c + new Vector2(half, -half), bl = c + new Vector2(-half, -half);
        s.Line(tl, tr, Graphite, 2.4f); s.Line(tr, br, Graphite, 2.4f); s.Line(br, bl, Graphite, 2.4f); s.Line(bl, tl, Graphite, 2.4f);
        for (int k = 1; k <= 2; k++)
        {
            float y = c.y + half - k * blockSize / 3f;
            s.Line(new Vector2(c.x - half + 5f, y), new Vector2(c.x + half - 5f, y), Graphite, 1.4f, 1f, 1, 0.55f, 0f);
        }
        s.Line(bl + new Vector2(7f, 7f), tr - new Vector2(7f, 7f), Graphite, 1.3f, 1f, 1, 0.5f, 0f);
        s.Loop(c, new Vector2(2.5f, 2.5f), Graphite, 3f, 1f);
        grows.Add(new Grow { sketch = s, delay = 0f, duration = sketchTime });

        if (!string.IsNullOrWhiteSpace(diagram.objectLabel))
        {
            RectTransform label = Hand(diagram.objectLabel, 28f, Ink, tl + new Vector2(12f, -6f), new Vector2(0f, 1f), -2f, TextAlignmentOptions.TopLeft);
            label.localScale = Vector3.one; // the object's label is there from the start
        }
    }

    // ΣF of the forces drawn: "ΣF = 0", or the size and direction when it points straight along one axis.
    private static string NetForce(ForceDiagram d)
    {
        if (d.forces.Count < 2) return null;
        Vector2 net = Vector2.zero;
        foreach (DiagramForce f in d.forces)
        {
            if (f.unit != "N") return null;
            Vector2 dir = f.direction == DiagramForce.Direction.Right ? Vector2.right : f.direction == DiagramForce.Direction.Left ? Vector2.left
                        : f.direction == DiagramForce.Direction.Up ? Vector2.up : Vector2.down;
            net += dir * f.newtons;
        }
        bool zx = Mathf.Abs(net.x) < 0.05f, zy = Mathf.Abs(net.y) < 0.05f;
        if (zx && zy) return "ΣF = 0";
        if (!zx && !zy) return null;
        string arrow = !zx ? (net.x > 0 ? "→" : "←") : (net.y > 0 ? "↑" : "↓");
        return $"ΣF = {Number(Mathf.Abs(zx ? net.y : net.x))} N {arrow}";
    }

    // A free place near the object for a note: beside it where no sideways arrow is, above it if nothing points up,
    // else a top corner of the sketch. Each spot is used once.
    private Vector2 Spot(Vector2 c, float half, bool up, bool down, bool left, bool right, bool supported)
    {
        float w = area.x * 0.5f, h = area.y * 0.5f;
        List<Vector2> options = new List<Vector2>();
        if (!right && c.x + half + 220f <= w) { options.Add(c + new Vector2(half + 125f, half * 0.55f)); options.Add(c + new Vector2(half + 125f, -half * 0.35f)); }
        if (!left && c.x - half - 220f >= -w) { options.Add(c + new Vector2(-half - 125f, half * 0.55f)); options.Add(c + new Vector2(-half - 125f, -half * 0.35f)); }
        if (!up && c.y + half + 100f <= h) options.Add(c + new Vector2(0f, half + 64f));
        if (up) { options.Add(new Vector2(-w + 120f, h - 34f)); options.Add(new Vector2(w - 120f, h - 34f)); }
        else { options.Add(new Vector2(w - 120f, h - 34f)); options.Add(new Vector2(-w + 120f, h - 34f)); }
        foreach (Vector2 o in options)
        {
            bool free = true;
            foreach (Vector2 t in taken) if ((t - o).sqrMagnitude < 90f * 90f) { free = false; break; }
            if (free) { taken.Add(o); return o; }
        }
        return new Vector2(w - 120f, -h + 40f);
    }

    private void Mark(RectTransform label) => taken.Add(label.anchoredPosition);

    private void Update()
    {
        if (grows.Count == 0) return;
        clock += Time.unscaledDeltaTime;
        Animate();
    }

    private void Animate()
    {
        foreach (Grow g in grows)
        {
            float t = Mathf.Clamp01((clock - g.delay) / Mathf.Max(0.01f, g.duration));
            if (g.sketch != null) g.sketch.Reveal = 1f - (1f - t) * (1f - t) * (1f - t); // fast start, soft landing
            if (g.label == null) continue;
            float pop = Mathf.Clamp01((clock - g.delay - g.duration * 0.7f) / 0.15f);
            float s = pop <= 0f ? 0f : pop >= 1f ? 1f : 1f + 0.2f * Mathf.Sin(pop * Mathf.PI);
            g.label.localScale = new Vector3(s, s, 1f);
        }
    }

    private SketchGraphic NewSketch(string name, int seed)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        drawn.Add(go);
        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = area;
        SketchGraphic g = go.AddComponent<SketchGraphic>();
        g.raycastTarget = false;
        g.Clear(seed);
        g.Reveal = 0f;
        return g;
    }

    // A handwritten label (Caveat), sized to its text, kept inside the sketch area.
    private RectTransform Hand(string text, float size, Color color, Vector2 pos, Vector2 pivot, float angle,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        GameObject go = new GameObject("Note", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        drawn.Add(go);
        RectTransform rt = (RectTransform)go.transform;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (handFont != null) t.font = handFont;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.lineSpacing = -18f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.text = text;
        Vector2 pref = t.GetPreferredValues(text);
        rt.sizeDelta = pref + new Vector2(6f, 0f);
        rt.pivot = pivot;
        float w = area.x * 0.5f, x0 = pos.x - pivot.x * rt.sizeDelta.x, x1 = x0 + rt.sizeDelta.x;
        if (x0 < -w) pos.x += -w - x0;
        else if (x1 > w) pos.x -= x1 - w;
        rt.anchoredPosition = pos;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        rt.localScale = Vector3.zero; // pops in when its arrow is drawn
        return rt;
    }

    private static string Number(float v) => Mathf.Approximately(v, Mathf.Round(v)) ? v.ToString("0", CultureInfo.InvariantCulture) : v.ToString("0.#", CultureInfo.InvariantCulture);

#if UNITY_EDITOR
    public void EditorSetup(TMP_FontAsset hand) => handFont = hand;
#endif
}

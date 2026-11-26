using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One Motion Journal entry (the field journal of Wren Alder): a title and one or more pages.
/// Create with Assets > Create > Shards of Motion > Journal Entry, fill it in the Inspector, and drag it
/// into a JournalStone's Entry field. Players turn pages with Interact.
///
/// Writing guide: Big Idea = one plain sentence anyone can follow. Notes = Wren's voice, first person.
/// Look Closer = the formulas with this room's real numbers (one per line). Keep each page short.
/// In Notes, wrap a key phrase in &lt;mark&gt;...&lt;/mark&gt; to give it a watercolour highlight.
/// </summary>
[CreateAssetMenu(menuName = "Shards of Motion/Journal Entry")]
public class JournalEntry : ScriptableObject
{
    public string title = "Journal";
    [Tooltip("Optional. Wren's handwritten note in the top corner of the left page, e.g. \"Room 1 · the old crate\".")]
    public string fieldNote;
    public List<JournalPage> pages = new List<JournalPage>();
    [Tooltip("Wren's tip for this room. After players have spent a while in the room, the journal stone glows and " +
             "this tip is added as the last page. One or two short sentences that point the way without solving it.")]
    [TextArea(2, 5)] public string tip;
    [Tooltip("Wren's sketch of the room (made by Tools > Shards of Motion > Journal > Draw Room Sketches): what powers what, " +
             "the weights plates need, where things move, where the exit is. Shown as a clue page near the end of the entry.")]
    public Sprite sketch;
    [TextArea(1, 3)] public string sketchCaption;
}

[Serializable]
public class JournalPage
{
    [TextArea(2, 3)] public string bigIdea;
    [TextArea(3, 6)] public string notes;
    [Tooltip("Formulas with this room's numbers, one per line.")]
    [TextArea(2, 5)] public string lookCloser;
    [TextArea(1, 3)] public string funFact;
    [Tooltip("A short note from Player 1 (Kinetic Burst), shown in orange.")]
    public string marginP1;
    [Tooltip("A short note from Player 2 (Wind Tether), shown in cyan.")]
    public string marginP2;
    public ForceDiagram diagram = new ForceDiagram();
    [Tooltip("Optional picture shown in the diagram card instead of a force diagram (e.g. Wren's room sketch).")]
    public Sprite sketch;
    [Tooltip("Optional. A short handwritten remark next to the force sketch, with an arrow to the object (\"won't budge!\").")]
    public string sketchNote;
    [Tooltip("The little pencil doodle beside Wren's notes. Auto picks one; None leaves the margin empty.")]
    public JournalDoodle.Kind doodle = JournalDoodle.Kind.Auto;
    [Tooltip("Optional handwritten caption under the doodle (\"also not moving.\").")]
    public string doodleNote;
}

/// <summary>A free-body diagram: one object and the forces acting on it, drawn to scale on the page.</summary>
[Serializable]
public class ForceDiagram
{
    public bool show = false;
    [Tooltip("Written on the object, e.g. \"Stone 2 kg\".")]
    public string objectLabel = "2 kg";
    public List<DiagramForce> forces = new List<DiagramForce>();
    [TextArea(1, 3)] public string caption;
}

[Serializable]
public class DiagramForce
{
    public enum Direction { Right, Left, Up, Down }
    public enum Kind { Push, Pull, Friction, Weight, Normal, Impulse }

    public string label = "Push";
    [Tooltip("Size of the force in newtons (sets the arrow length). For an impulse, N·s.")]
    public float newtons = 10f;
    public Direction direction = Direction.Right;
    [Tooltip("Push = orange (P1), Pull = cyan (P2), Friction = red, Weight = brown, Normal = green, Impulse = gold.")]
    public Kind kind = Kind.Push;
    [Tooltip("Unit shown after the number.")]
    public string unit = "N";
    [Tooltip("Optional. The most this force could be (e.g. static friction's limit μ·N). Drawn as a dashed extension " +
             "past the arrow, with a note. 0 = none.")]
    [Min(0f)] public float limit = 0f;
}

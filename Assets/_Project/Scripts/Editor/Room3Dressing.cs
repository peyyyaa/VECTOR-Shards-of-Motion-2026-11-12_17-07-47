using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Shards of Motion > Room 3 > 2. Apply Visual Pass.
/// RoomDresser dresses the graybox automatically (floors, the arch, the acid, the bridge deck, plate, shrine, sign);
/// this adds Room 3's decoration: "Together We Move" - a broken causeway under a mossy stone arch, a cargo ferry, green acid.
/// Darkened Village props in the background, plants on the arch and landing, moss hanging from the arch.
/// Nothing sits on a puzzle path. Room-local coordinates: floor top y = -4.5, arch top y = 0, exit landing top y = -1.5.
/// </summary>
public static class Room3Dressing
{
    private const string Room3Path = "Assets/_Project/Prefabs/Rooms/Region1/R1_Room03.prefab";

    [MenuItem("Tools/Shards of Motion/Room 3/2. Apply Visual Pass")]
    public static void Apply()
    {
        if (!ForestDecor.Ensure()) { Debug.LogError("Room 3 visuals: tree art is missing (see above). Nothing was changed."); return; }
        bool ok = RoomDresser.Dress(Room3Path, ctx =>
        {
            // Trees in depth (ForestDecor), tinted a little greener for the misty ruins painting.
            Color far = new Color(0.88f, 1f, 0.95f), mid = new Color(0.86f, 0.96f, 0.9f);
            ForestDecor.Far(ctx.Decor, ForestDecor.XL, -6.2f, -5.1f, far);             // behind the left bank
            ForestDecor.Far(ctx.Decor, ForestDecor.Dead, -2.4f, -5.1f, far);           // bare trunk by the dock lamp
            ForestDecor.Far(ctx.Decor, ForestDecor.L, 2.4f, -0.6f, far, flip: true);   // standing behind the arch (base hidden by it)
            ForestDecor.Far(ctx.Decor, ForestDecor.M, 8.0f, -5.1f, far);               // behind the exit landing
            // Mid: one pine behind the ruined brick wall, one rising out of the acid right of the arch.
            ForestDecor.Mid(ctx.Decor, ForestDecor.M, -7.8f, -4.6f, mid);
            ForestDecor.Mid(ctx.Decor, ForestDecor.S, 5.3f, -5.0f, mid);
            // Near: a dark crown over the top-right corner, above the exit landing's sign.
            ForestDecor.NearCrown(ctx.Decor, 1.6f, new Color(0.8f, 0.9f, 0.92f));

            // Background: ruins of the old causeway town.
            ctx.BackProp("TX Village Props - Brick Wall", -7.2f, -4.5f);
            ctx.Prop(ctx.Village, "TX Village Props - Road Sign 01", 8.7f, -1.5f);      // signpost on the exit landing: "this way"
            ctx.BackProp("TX Village Props - Wood Logs", -9.6f, -4.5f, 0.55f);

            ctx.Lamp(-1.6f, -4.5f); // the ferry dock lamp

            // Plants.
            ctx.Prop(ctx.Forest, "TX Village Props - Grass 02", -7.6f, -4.5f);
            ctx.Prop(ctx.Forest, "TX Village Props - Grass 04", 0.6f, 0f);        // arch top
            ctx.Prop(ctx.Forest, "TX Village Props - Grass 01", 3.2f, 0f);        // arch top
            ctx.Prop(ctx.Forest, "TX Village Props - Grass 05", 9.4f, -1.5f);     // exit landing
            ctx.Hanging("TX Village Props - Grass 08", -0.7f, -2.7f);              // under the arch, at the tunnel mouths
            ctx.Hanging("TX Village Props - Grass 07", 3.6f, -2.7f);

            ctx.Prop(ctx.Village, "TX Village Props - Rock 01", 1.1f, 0f, "Props", -1); // arch top

            // Last: a row of dark bushes along the bottom edge, on the clear stretches of floor (ForestDecor.BushRow).
            ForestDecor.BushRow(ctx.Room, ctx.Decor, ForestDecor.Olive, Color.white);
        });
        if (ok) Debug.Log("Room 3 visual pass applied to " + Room3Path + ".");
    }
}

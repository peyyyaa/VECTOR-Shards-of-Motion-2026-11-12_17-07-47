using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The sounds of a body of water (the Interactive Pixel Water areas): a splash when a player, crate or cart goes in or comes
/// out (bigger for a faster or heavier one), and it tells footsteps they are wading (Sfx.Surface: "water").
/// Added automatically by Sfx to every Pixel Water object (it uses that object's trigger collider); nothing to set up.
/// </summary>
public class WaterSound : MonoBehaviour
{
    private static readonly List<WaterSound> all = new List<WaterSound>();
    private Collider2D area;

    private void OnEnable() { area = GetComponent<Collider2D>(); all.Add(this); }
    private void OnDisable() => all.Remove(this);

    /// <summary>Is this point in any water?</summary>
    public static bool InWater(Vector2 point)
    {
        foreach (WaterSound w in all) if (w != null && w.area != null && w.area.OverlapPoint(point)) return true;
        return false;
    }

    private void OnTriggerEnter2D(Collider2D other) => Splash(other, 1f);
    private void OnTriggerExit2D(Collider2D other) => Splash(other, 0.6f);

    private void Splash(Collider2D other, float scale)
    {
        Rigidbody2D rb = other.attachedRigidbody;
        if (rb == null || Time.timeSinceLevelLoad < 0.5f) return; // not the bodies that start in the water
        float speed = Mathf.Abs(rb.linearVelocity.y) + Mathf.Abs(rb.linearVelocity.x) * 0.3f;
        if (speed < 0.6f) return;
        float size = Mathf.Clamp01(speed / 8f) * Mathf.Clamp(rb.mass / 2f, 0.6f, 1.4f);
        Sfx.Play(size > 0.55f ? "splash_big" : "splash_small", other.bounds.center, (0.4f + 0.6f * size) * scale);
    }
}

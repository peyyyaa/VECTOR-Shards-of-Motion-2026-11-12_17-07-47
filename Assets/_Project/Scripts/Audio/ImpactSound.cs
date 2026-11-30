using UnityEngine;

/// <summary>
/// The sounds of a physics body (crates, the cart, ore, the hammer), by what it is made of (from its name: Ore / Rock /
/// Rubble / Stone = stone; Hammer / Weight / Iron / Metal = metal; anything else, e.g. the wooden crates = wood):
///   - a thud when it hits something hard enough, louder for a harder hit (impact speed, m/s), a little lower for a
///     heavier body;
///   - wooden crates SCRAPE while they slide along the ground (pushed or still sliding): recorded wood-on-stone scrapes, one
///     after another, closer together and louder the faster they move; silent when they stop or leave the ground.
/// Added automatically by Sfx to every moving physics body that isn't a player; nothing to set up.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ImpactSound : MonoBehaviour
{
    private const float Quietest = 2.5f, Loudest = 12f;   // impact speeds (m/s): below Quietest, silence
    private const float ScrapeFrom = 0.25f, ScrapeFull = 3f; // sliding speeds (m/s)

    private Rigidbody2D body;
    private string material;
    private bool scrapes;
    private bool onGround;
    private float scrapeLevel, nextScrape;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        string n = name;
        material = n.Contains("Ore") || n.Contains("Rock") || n.Contains("Rubble") || n.Contains("Stone") ? "stone"
                 : n.Contains("Hammer") || n.Contains("Weight") || n.Contains("Iron") || n.Contains("Metal") ? "metal" : "wood";
        scrapes = (n.Contains("Block") || n.Contains("Crate") || n.Contains("Box")) && GetComponent<HeartCart>() == null; // the cart rolls
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < Quietest || IsPlayer(collision)) return;
        float loud = Mathf.InverseLerp(Quietest, Loudest, speed);
        float pitch = Mathf.Clamp(1.2f - body.mass * 0.06f, 0.7f, 1.25f); // heavier: lower
        Sfx.Play("thud_" + material, collision.GetContact(0).point, 0.35f + 0.65f * loud, pitch);
    }

    // Resting on (or sliding along) something below it, other than a player.
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!scrapes || IsPlayer(collision)) return;
        for (int i = 0; i < collision.contactCount; i++)
            if (collision.GetContact(i).normal.y > 0.5f) { onGround = true; return; }
    }

    private void FixedUpdate()
    {
        if (!scrapes) return;
        float slide = onGround ? Mathf.Abs(body.linearVelocity.x) : 0f;
        onGround = false; // set again by OnCollisionStay2D this step
        float target = slide < ScrapeFrom ? 0f : Mathf.Clamp01(0.25f + 0.75f * (slide - ScrapeFrom) / (ScrapeFull - ScrapeFrom));
        scrapeLevel = Mathf.MoveTowards(scrapeLevel, target, Time.fixedDeltaTime * 6f);
        nextScrape -= Time.fixedDeltaTime;
        if (scrapeLevel > 0.05f && nextScrape <= 0f)
        {
            nextScrape = Mathf.Lerp(0.7f, 0.3f, scrapeLevel); // faster: scrapes closer together
            float heavy = Mathf.Clamp(body.mass / 2f, 0.6f, 1.3f);
            Sfx.Play("push_wood", body.position, scrapeLevel * heavy, 1.05f - body.mass * 0.04f);
        }
        else if (scrapeLevel <= 0.05f) nextScrape = 0f; // the first scrape comes as soon as it moves
    }

    private static bool IsPlayer(Collision2D c) => c.rigidbody != null && c.rigidbody.GetComponent<PlayerMovement>() != null;
}

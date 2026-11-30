using UnityEngine;

/// <summary>
/// The sound of something that moves by itself: a lift or platform (a creaking wooden rumble), a gate (stone grinding),
/// the chain lift (clanking chain), the balance lift's pulley (rope creak). While the tracked object moves, its loop
/// plays, louder the faster it goes; when it starts or stops, a short knock (a clunk, a stone thunk, a chain clank).
/// Like every positional sound it fades out away from the camera, so machines in other rooms stay quiet.
/// Added automatically by Sfx to Movers, balance lifts and chain lifts; nothing to set up.
/// </summary>
public class MotionSound : MonoBehaviour
{
    private Transform tracked;
    private string kind = "lift";
    private float fullSpeed = 2f;
    private Vector3 last;
    private bool moving;
    private float level, stillFor;
    private AudioSource loop;

    /// <summary>kind: lift, gate, chain or pulley (sounds loop_kind and stop_kind). fullSpeed: m/s at full loudness.</summary>
    public void Setup(Transform target, string soundKind, float speedForFull)
    {
        tracked = target != null ? target : transform;
        kind = soundKind;
        fullSpeed = Mathf.Max(0.1f, speedForFull);
        last = tracked.position;
    }

    private void Awake() { if (tracked == null) Setup(transform, kind, fullSpeed); }

    private void FixedUpdate()
    {
        if (tracked == null) return;
        Vector3 p = tracked.position;
        float speed = (p - last).magnitude / Time.fixedDeltaTime;
        last = p;
        bool now = speed > 0.12f;
        stillFor = now ? 0f : stillFor + Time.fixedDeltaTime;
        if (now && !moving) { moving = true; Sfx.Play("stop_" + kind, p, 0.6f); }                        // starts: a knock
        else if (!now && moving && stillFor > 0.12f) { moving = false; Sfx.Play("stop_" + kind, p, 0.9f); } // stops

        float target = moving ? Mathf.Clamp01(0.35f + 0.65f * speed / fullSpeed) : 0f;
        level = Mathf.MoveTowards(level, target, Time.fixedDeltaTime * 4f);
        float near = Sfx.Nearness(p);
        if (level * near > 0.01f)
        {
            if (loop == null) loop = Sfx.Loop("loop_" + kind, 0f);
            Sfx.SetLoop(loop, "loop_" + kind, level * near, 0.9f + 0.2f * level);
        }
        else if (loop != null) { Sfx.Stop(loop); loop = null; }
    }

    private void OnDisable() { Sfx.Stop(loop); loop = null; moving = false; }
}

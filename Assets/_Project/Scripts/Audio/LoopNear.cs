using UnityEngine;

/// <summary>
/// A looping sound that belongs to a place (e.g. flowing water along a current): it plays while this object's Behaviour
/// (e.g. the current's AreaEffector2D) is on, louder the nearer the camera is, silent far away.
/// Added automatically by Sfx (water currents); nothing to set up.
/// </summary>
public class LoopNear : MonoBehaviour
{
    private string id;
    private Behaviour whileOn;
    private float level;
    private AudioSource loop;

    public void Setup(string soundId, Behaviour onlyWhileOn)
    {
        id = soundId;
        whileOn = onlyWhileOn;
    }

    private void Update()
    {
        if (string.IsNullOrEmpty(id)) return;
        bool on = whileOn == null || (whileOn.enabled && whileOn.gameObject.activeInHierarchy);
        Vector3 at = TryGetComponent(out Collider2D c) ? (Vector3)c.bounds.center : transform.position;
        level = Mathf.MoveTowards(level, on ? Sfx.Nearness(at) : 0f, Time.unscaledDeltaTime * 2f);
        if (level > 0.01f)
        {
            if (loop == null) loop = Sfx.Loop(id, 0f);
            Sfx.SetLoop(loop, id, level);
        }
        else if (loop != null) { Sfx.Stop(loop); loop = null; }
    }

    private void OnDisable() { Sfx.Stop(loop); loop = null; level = 0f; }
}

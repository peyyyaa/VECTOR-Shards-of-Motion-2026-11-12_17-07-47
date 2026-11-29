using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The two ability medallions in the bottom corners (part of UI_Canvas), one per player: a dark round medallion with
/// the ability's icon, a ring around it in the player's colour, "P1" / "P2" and the key or button that uses it on a
/// white key cap (read from that player's PlayerInputReader, so it follows keyboard half or gamepad).
///   Kinetic Burst (impulse, 0.5 s cooldown): the ring empties when it fires and fills back up as it recharges;
///                 the medallion gives a small pop when it is ready again.
///   Wind Tether   (continuous force, no cooldown): the ring glows and the swirl turns while an object is tethered.
/// Only reads the abilities (KineticBurst.CooldownFraction, WindTether.Target); it changes nothing.
/// Hidden while the dialogue box, a full-screen menu or the credits are up, and when the players aren't in the scene.
/// </summary>
public class AbilityMedallions : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public RectTransform medallion;
        public Image ring;
        public RectTransform icon;
        public TMP_Text key;
        public RectTransform keyCap;
        public Color color = Color.white;
    }

    [SerializeField] private CanvasGroup group;
    [SerializeField] private Slot[] slots = new Slot[2]; // P1, P2
    [Tooltip("Ring opacity while recharging (Burst) or idle (Tether).")]
    [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.45f;
    [Tooltip("Degrees per second the swirl turns while tethering.")]
    [SerializeField] private float swirlSpeed = 240f;

    private readonly PlayerInputReader[] readers = new PlayerInputReader[2];
    private readonly KineticBurst[] bursts = new KineticBurst[2];
    private readonly WindTether[] tethers = new WindTether[2];
    private readonly float[] pop = new float[2];
    private readonly bool[] wasCharging = new bool[2];
    private float findTimer;

    private void Update()
    {
        if ((findTimer -= Time.unscaledDeltaTime) <= 0f)
        {
            findTimer = 1f;
            Array.Clear(readers, 0, 2);
            foreach (PlayerInputReader r in FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None))
                if (r.PlayerIndex == 0 || r.PlayerIndex == 1) readers[r.PlayerIndex] = r;
            for (int i = 0; i < 2; i++) Refresh(i);
        }
        bool hide = readers[0] == null || HudRules.MenuUp;
        group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 5f);

        for (int i = 0; i < 2; i++)
        {
            Slot s = slots[i];
            if (s == null || s.ring == null) continue;
            float alpha = idleAlpha;
            if (bursts[i] != null)
            {
                float left = bursts[i].CooldownFraction;
                bool charging = left > 0f;
                s.ring.fillAmount = 1f - left;
                alpha = charging ? idleAlpha : 1f;
                if (wasCharging[i] && !charging) pop[i] = 1f; // ready again
                wasCharging[i] = charging;
            }
            else if (tethers[i] != null)
            {
                bool active = tethers[i].Target != null;
                s.ring.fillAmount = 1f;
                alpha = active ? 1f : idleAlpha;
                if (active && s.icon != null) s.icon.Rotate(0f, 0f, swirlSpeed * Time.deltaTime); // stops while paused
            }
            Color c = s.color;
            c.a = alpha;
            s.ring.color = c;

            pop[i] = Mathf.Max(0f, pop[i] - Time.unscaledDeltaTime * 5f);
            if (s.medallion != null) s.medallion.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(pop[i] * Mathf.PI));
        }
    }

    // Finds the player's ability and shows their key; the key cap grows to fit long names ("Right Ctrl").
    private void Refresh(int i)
    {
        Slot s = slots[i];
        PlayerInputReader r = readers[i];
        bursts[i] = r != null ? r.GetComponent<KineticBurst>() : null;
        tethers[i] = r != null ? r.GetComponent<WindTether>() : null;
        if (s == null || s.key == null) return;
        string key = r != null ? r.AbilityDisplayName : "";
        if (s.key.text == key) return;
        s.key.text = key;
        if (s.keyCap != null) s.keyCap.sizeDelta = new Vector2(Mathf.Max(48f, s.key.GetPreferredValues(key).x + 26f), s.keyCap.sizeDelta.y);
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, Slot[] playerSlots)
    {
        group = canvasGroup; slots = playerSlots;
    }
#endif
}

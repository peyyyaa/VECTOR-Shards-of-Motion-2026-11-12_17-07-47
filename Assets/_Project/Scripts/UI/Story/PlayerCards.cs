using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Two small paper cards in the bottom corners (part of UI_Canvas), one per player, in the player's colour: their
/// ability's icon, its name and the key or button that uses it, e.g. "P1 · Kinetic Burst   [F]". They follow each
/// player's own controls (keyboard half or gamepad), read from that player's PlayerInputReader. Hidden while the
/// dialogue box, a full-screen menu or the credits are up, and when the players aren't in the scene.
/// </summary>
public class PlayerCards : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text[] keys = new TMP_Text[2]; // P1, P2

    private readonly PlayerInputReader[] readers = new PlayerInputReader[2];
    private float findTimer;

    private void Update()
    {
        if ((findTimer -= Time.unscaledDeltaTime) <= 0f)
        {
            findTimer = 1f;
            readers[0] = readers[1] = null;
            foreach (PlayerInputReader r in FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None))
                if (r.PlayerIndex == 0 || r.PlayerIndex == 1) readers[r.PlayerIndex] = r;
            for (int i = 0; i < 2; i++)
                if (keys[i] != null) keys[i].text = readers[i] != null ? $"[{readers[i].AbilityDisplayName}]" : "";
        }
        bool hide = readers[0] == null || MenuFreeze.Active || PauseMenu.IsPaused || CreditsRoll.Playing
                    || (UIRoot.Instance != null && UIRoot.Instance.Dialogue != null && UIRoot.Instance.Dialogue.IsOpen);
        group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 5f);
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, TMP_Text[] keyTexts)
    {
        group = canvasGroup; keys = keyTexts;
    }
#endif
}

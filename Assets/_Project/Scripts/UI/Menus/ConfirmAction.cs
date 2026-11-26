using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// "Are you sure?" in place, for actions that lose progress or leave (Pause: Restart room, Return to Village, Quit to
/// Title). Pressing the button swaps its label for "Sure?  No  Yes" inside the same button, with No selected:
/// No (or Esc / B, through Cancel) goes back to the button; Yes runs the action (Confirmed).
/// The confirmation hides again whenever the menu closes.
/// </summary>
[RequireComponent(typeof(Button))]
public class ConfirmAction : MonoBehaviour
{
    [SerializeField] private GameObject label;
    [SerializeField] private GameObject confirm;
    [SerializeField] private Button no;
    [SerializeField] private Button yes;

    public event Action Confirmed;

    public bool IsAsking => confirm != null && confirm.activeSelf;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Ask);
        no.onClick.AddListener(Cancel);
        yes.onClick.AddListener(() => { Hide(); Confirmed?.Invoke(); });
        Hide();
    }

    public void Ask()
    {
        label.SetActive(false);
        confirm.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(no.gameObject);
    }

    public void Cancel()
    {
        Hide();
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    private void Hide()
    {
        if (confirm != null) confirm.SetActive(false);
        if (label != null) label.SetActive(true);
    }

    private void OnDisable() => Hide();

#if UNITY_EDITOR
    public void EditorSetup(GameObject normalLabel, GameObject confirmGroup, Button noButton, Button yesButton)
    {
        label = normalLabel; confirm = confirmGroup; no = noButton; yes = yesButton;
    }
#endif
}

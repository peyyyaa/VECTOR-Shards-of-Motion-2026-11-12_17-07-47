using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One project in the Village Fund ledger: its name and description, and a button that reads "Fund (3)",
/// "Need 2 more" or (greyed out) "Funded". Built by Create UI Prefabs; FundPanel fills it in.
/// Ledger look (optional, PaperMenuBuilder.Fund): the price shows on its own badge, so the button just says "Fund";
/// its face is green when the shards cover the price and cream when not; once funded the button is hidden and a
/// Funded mark (moss tick + word) shows instead, and the name turns the accent colour.
/// </summary>
public class FundRow : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonText;
    [Header("Ledger look (optional)")]
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Image buttonFace;
    [SerializeField] private Sprite affordFace;
    [SerializeField] private Sprite needFace;
    [SerializeField] private Color affordText = Color.white;
    [SerializeField] private Color needText = new Color32(34, 40, 40, 255);
    [SerializeField] private GameObject fundedMark;
    [SerializeField] private Color fundedName = new Color32(62, 98, 48, 255);

    private static readonly Color Ink = new Color32(74, 47, 28, 255), Green = new Color32(62, 98, 48, 255);

    public Button Button => button;

    public void Init(FundPanel panel, int index) => button.onClick.AddListener(() => panel.Fund(index));

    public void Show(VillageFund.Project p, int balance)
    {
        bool funded = VillageFund.IsFunded(p);
        nameText.text = p.name;
        descriptionText.text = funded ? $"Done! See {p.where}." : p.description;
        button.interactable = !funded;
        if (fundedMark == null) // the original row: everything on the button
        {
            nameText.color = funded ? Green : Ink;
            buttonText.text = funded ? "Funded" : balance >= p.price ? $"Fund ({p.price})" : $"Need {p.price - balance} more";
            return;
        }
        bool afford = balance >= p.price;
        nameText.color = funded ? fundedName : needText;
        if (priceText != null) priceText.text = p.price.ToString();
        button.gameObject.SetActive(!funded);
        fundedMark.SetActive(funded);
        buttonText.text = afford ? "Fund" : $"Need {p.price - balance} more";
        buttonText.color = afford ? affordText : needText;
        if (buttonFace != null && affordFace != null && needFace != null) buttonFace.sprite = afford ? affordFace : needFace;
    }

    // Mouse: hovering selects the row's button, like moving there with the keys.
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.interactable) EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }

#if UNITY_EDITOR
    public void EditorSetup(TMP_Text title, TMP_Text description, Button fundButton, TMP_Text fundLabel)
    {
        nameText = title; descriptionText = description; button = fundButton; buttonText = fundLabel;
    }

    public void EditorSetupLedger(TMP_Text price, Image face, Sprite affordSprite, Sprite needSprite, Color affordLabel, Color needLabel,
        GameObject funded, Color fundedNameColor)
    {
        priceText = price; buttonFace = face; affordFace = affordSprite; needFace = needSprite; affordText = affordLabel; needText = needLabel;
        fundedMark = funded; fundedName = fundedNameColor;
    }
#endif
}

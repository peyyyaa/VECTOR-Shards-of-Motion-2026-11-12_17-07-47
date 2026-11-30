using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Inventory screen (HUD menu bar: satchel button; part of UI_Canvas): the things the players carry, read straight
/// from the save. It is only a list to look at: no equipping, no dragging, nothing to use.
///   - Motion Shards: how many are carried (all collected), found / total in the region, and the Village Fund balance
///     left to spend at Bram's forge (VillageFund.Balance).
///   - Key items: the machine parts (QuestItem ids in the save) and the Great Shard (save event region1_complete).
/// Items not found yet show as a dark outline with "???" and a hint. If nothing at all has been found, a short note
/// says so (the empty satchel).
///
/// The item list (name, icon, description) is set in the Inspector: one entry per row, same order as the rows.
/// Kind decides where "found" comes from: MotionShards (the save's shard list), QuestItem (Id = the QuestItem id,
/// e.g. R1_Part_Flywheel) or SaveEvent (Id = a save event, e.g. region1_complete).
///
/// Grid look (optional, PaperMenuBuilder.Inventory): instead of rows, one holder per item in a grid (icon, a count for
/// the shards, a dark silhouette until found) and a detail card for the selected holder (big icon, name, Found / Not
/// found yet, description). Moving through the grid (keys, stick, mouse hover) shows each item; Esc / B closes.
/// </summary>
public class InventoryPanel : HudPanel
{
    public enum Kind { MotionShards, QuestItem, SaveEvent }

    [Serializable]
    public class Item
    {
        public string name;
        public Kind kind;
        [Tooltip("QuestItem id or save event id (not used for MotionShards).")]
        public string id;
        public Sprite icon;
        [TextArea] public string description;
        [Tooltip("Shown instead of the description until it's found.")]
        public string notFound = "Not found yet.";
    }

    [Serializable]
    public class Row
    {
        public Image icon;
        public TMP_Text name;
        public TMP_Text detail;
        public TMP_Text count;
    }

    [SerializeField] private RegionMapData map;
    [SerializeField] private Item[] items = new Item[0];
    [SerializeField] private Row[] rows = new Row[0];
    [SerializeField] private TMP_Text emptyNote;

    [Serializable]
    public class Slot
    {
        public Button button;
        public Image icon;
        public TMP_Text count;
    }

    [Header("Grid look (optional)")]
    [Tooltip("One holder per item, same order as Items. Empty = the row list.")]
    [SerializeField] private Slot[] slots = new Slot[0];
    [SerializeField] private Image detailIcon;
    [SerializeField] private TMP_Text detailName;
    [SerializeField] private TMP_Text detailStatus;
    [SerializeField] private TMP_Text detailText;

    private bool[] owned = new bool[0];
    private string[] details = new string[0];
    private static readonly Color FoundColour = new Color32(75, 102, 38, 255), MissingColour = new Color32(92, 88, 78, 255);

    private bool Grid => slots != null && slots.Length > 0;

    protected override string OpenSound => "satchel";
    protected override string CloseSound => "satchel";

    protected override Selectable FirstSelection => Grid && slots[0].button != null ? slots[0].button : close;

    protected override void OnFirstOpen()
    {
        if (!Grid) return;
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            MenuFocus focus = slots[i].button != null ? slots[i].button.GetComponent<MenuFocus>() : null;
            if (focus != null) focus.Selected += () => ShowDetail(index);
        }
    }

    private static readonly Color Silhouette = new Color32(74, 47, 28, 90);

    protected override void Refresh()
    {
        if (Grid) { RefreshGrid(); return; }
        int owned = 0;
        for (int i = 0; i < rows.Length; i++)
        {
            Row row = rows[i];
            bool used = i < items.Length;
            row.icon.transform.parent.gameObject.SetActive(used); // the row's card
            if (!used) continue;

            Item item = items[i];
            bool has;
            string count = "", detail = item.description;
            switch (item.kind)
            {
                case Kind.MotionShards:
                    int carried = SaveSystem.Data.shards.Count;
                    has = carried > 0;
                    count = $"x{carried}";
                    if (map != null)
                    {
                        (int found, int total) = map.ShardTotals();
                        detail = $"{item.description}\n{found}/{total} found in {map.regionName}   ·   {VillageFund.Balance} left to spend at Bram's forge";
                    }
                    break;
                case Kind.QuestItem: has = SaveSystem.Data.questItems.Contains(item.id); break;
                default: has = SaveSystem.HasEvent(item.id); break;
            }
            if (has) owned++;

            bool showName = has || item.kind == Kind.MotionShards; // shards are always listed by name, even at 0
            row.icon.sprite = item.icon;
            row.icon.color = has ? Color.white : Silhouette;
            row.name.text = showName ? item.name : "???";
            row.detail.text = has ? detail : item.notFound;
            row.count.text = count;
        }
        emptyNote.gameObject.SetActive(owned == 0);
    }

    // ------------------------------------------------------------------ grid look

    private void RefreshGrid()
    {
        owned = new bool[items.Length];
        details = new string[items.Length];
        int count = 0;
        for (int i = 0; i < items.Length && i < slots.Length; i++)
        {
            Item item = items[i];
            string amount = "";
            details[i] = item.description;
            switch (item.kind)
            {
                case Kind.MotionShards:
                    int carried = SaveSystem.Data.shards.Count;
                    owned[i] = carried > 0;
                    amount = $"x{carried}";
                    if (map != null)
                    {
                        (int found, int total) = map.ShardTotals();
                        details[i] = $"{item.description}\n\n{found}/{total} found in {map.regionName}.\n{VillageFund.Balance} left to spend at Bram's forge.";
                    }
                    break;
                case Kind.QuestItem: owned[i] = SaveSystem.Data.questItems.Contains(item.id); break;
                default: owned[i] = SaveSystem.HasEvent(item.id); break;
            }
            if (owned[i]) count++;
            Slot slot = slots[i];
            if (slot.icon != null) { slot.icon.sprite = item.icon; slot.icon.color = owned[i] ? Color.white : Silhouette; }
            if (slot.count != null) slot.count.text = amount;
        }
        if (emptyNote != null) emptyNote.gameObject.SetActive(count == 0);
        ShowDetail(0);
    }

    // The detail card for item 'i': big icon, name ("???" until found, except the shards), status and description.
    private void ShowDetail(int i)
    {
        if (i < 0 || i >= items.Length || i >= owned.Length) return;
        Item item = items[i];
        bool has = owned[i];
        bool showName = has || item.kind == Kind.MotionShards;
        if (detailIcon != null) { detailIcon.sprite = item.icon; detailIcon.color = has ? Color.white : Silhouette; }
        if (detailName != null) detailName.text = showName ? item.name : "???";
        if (detailStatus != null)
        {
            detailStatus.text = has ? (item.kind == Kind.MotionShards ? $"Carried: {SaveSystem.Data.shards.Count}" : "Found") : "Not found yet";
            detailStatus.color = has ? FoundColour : MissingColour;
        }
        if (detailText != null) detailText.text = has ? details[i] : item.notFound;
    }

#if UNITY_EDITOR
    public void EditorSetup(RegionMapData data, Item[] itemList, Row[] rowList, TMP_Text empty, Button closeButton)
    {
        map = data; items = itemList; rows = rowList; emptyNote = empty; close = closeButton;
    }

    public void EditorSetupGrid(Slot[] holders, Image icon, TMP_Text nameText, TMP_Text status, TMP_Text text)
    {
        slots = holders; detailIcon = icon; detailName = nameText; detailStatus = status; detailText = text;
    }
#endif
}

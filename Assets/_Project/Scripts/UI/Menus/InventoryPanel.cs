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

    private static readonly Color Silhouette = new Color32(74, 47, 28, 90);

    protected override void Refresh()
    {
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

#if UNITY_EDITOR
    public void EditorSetup(RegionMapData data, Item[] itemList, Row[] rowList, TMP_Text empty, Button closeButton)
    {
        map = data; items = itemList; rows = rowList; emptyNote = empty; close = closeButton;
    }
#endif
}

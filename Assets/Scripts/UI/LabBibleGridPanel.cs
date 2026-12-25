using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LabBibleGridPanel : MonoBehaviour
{
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private MenuItemSlotView slotTemplate;
    private readonly List<MenuItemSlotView> pool = new List<MenuItemSlotView>();
    private readonly List<Selectable> active = new List<Selectable>();
    private const int Columns = 5;

    public static List<Item> Owned(IEnumerable<Item> items, IDictionary<int, Item> inventory)
    {
        var result = new List<Item>();
        var seen = new HashSet<int>();
        foreach (var item in items)
            if (item != null && item.itemType == EItemType.bible && item.itemId > 0 &&
                inventory.ContainsKey(item.itemId) && seen.Add(item.itemId)) result.Add(item);
        result.Sort((a,b) => a.itemId.CompareTo(b.itemId));
        return result;
    }

    public MenuItemSlotView Populate(List<Item> items, int id, int fallbackIndex,
        Action<MenuItemSlotView> selected, Action<MenuItemSlotView> clicked)
    {
        GridSlotNavigator.ClearNavigation(active);
        active.Clear();
        var content = scrollRect.content;
        while (pool.Count < items.Count) pool.Add(Instantiate(slotTemplate, content));
        int target = Mathf.Clamp(fallbackIndex, 0, Mathf.Max(0, items.Count - 1));
        for (int i = 0; i < pool.Count; i++)
        {
            var slot = pool[i];
            slot.gameObject.SetActive(i < items.Count);
            if (i >= items.Count) continue;
            Item item = items[i];
            if (item.itemId == id) target = i;
            slot.Bind(item, MenuItemSlotView.GetItemSprite(Parser.Instance, item), true, null, false, selected, clicked);
            slot.GetComponent<BibleLabFocus>().SetLevel(DataBase.Instance.GetBibleLevel(item.itemId));
            slot.Button.interactable = true;
            active.Add(slot.Button);
        }
        GridSlotNavigator.BuildNavigation(active, Columns, true, true);
        var grid = content.GetComponent<GridLayoutGroup>();
        int rows = (active.Count + Columns - 1) / Columns;
        float height = rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y + grid.padding.vertical;
        float viewHeight = scrollRect.viewport.rect.height;
        scrollRect.StopMovement();
        scrollRect.vertical = rows > 2;
        content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(height, viewHeight));
        content.anchoredPosition = new Vector2(0, Mathf.Clamp(content.anchoredPosition.y, 0, Mathf.Max(0, height - viewHeight)));
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        return active.Count == 0 ? null : pool[target];
    }

    public int Reveal(MenuItemSlotView slot)
    {
        int index = pool.IndexOf(slot);
        var content = scrollRect.content;
        var grid = content.GetComponent<GridLayoutGroup>();
        float top = index / Columns * (grid.cellSize.y + grid.spacing.y);
        float bottom = top + grid.cellSize.y + grid.padding.vertical;
        scrollRect.StopMovement();
        content.anchoredPosition = new Vector2(0,
            Mathf.Clamp(content.anchoredPosition.y, bottom - scrollRect.viewport.rect.height, top));
        return index;
    }

    public void Lock(bool locked)
    {
        scrollRect.enabled = !locked;
    }
}

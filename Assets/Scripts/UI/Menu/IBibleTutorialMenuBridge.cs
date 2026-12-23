using System;
using System.Collections.Generic;
using UnityEngine;

public interface IBibleTutorialMenuBridge
{
    int SelectedBibleItemIdForEquip { get; }

    event Action<int> OnBibleSlotSelectedForEquip;
    event Action<int, int> OnBibleEquipped;

    RectTransform GetMenuTabButtonRect(int tabIndex);
    GameObject GetMenuTabButton(int tabIndex);
    RectTransform GetBibleSlotRect(int bibleItemId);
    GameObject GetBibleSlotObject(int bibleItemId);
    void CollectBibleEquipSlotRects(List<RectTransform> buffer);
    GameObject GetDefaultBibleEquipSlotObject();
    void RefreshBibleEquipSlots();
}

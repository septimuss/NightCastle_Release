using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ItemSlot : MonoBehaviour, ISelectHandler
{
    public int itemSlotIndex;
    public Image itemImage;
    public Item selectedItem;

    void ISelectHandler.OnSelect(BaseEventData eventData)
    {
        // 커서 위치의 아이템 정보를 얻는다.
        if (DataBase.Instance.inventoryItems.TryGetValue(itemSlotIndex, out selectedItem))
        {
            Inventory.Instance.SetSelectItem(selectedItem);
        }
    }
}

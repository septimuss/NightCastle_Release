using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BodySlot : MonoBehaviour, ISelectHandler
{
    public int bodySlotIndex;
    public Item selectedBody;

    void ISelectHandler.OnSelect(BaseEventData eventData)
    {
        // 커서 위치의 아이템 정보를 얻는다.
        if (DataBase.Instance.inventoryItems.TryGetValue(bodySlotIndex, out selectedBody))
        {
            Inventory.Instance.SetSelectItem(selectedBody);
        }
    }
}


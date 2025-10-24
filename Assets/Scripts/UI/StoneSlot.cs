using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class StoneSlot : MonoBehaviour, ISelectHandler
{
    public int stoneSlotIndex;
    public Image stoneImage;
    public Item selectedStone;

    void ISelectHandler.OnSelect(BaseEventData eventData)
    {
        // 커서 위치의 아이템 정보를 얻는다.
        if (DataBase.Instance.inventoryItems.TryGetValue(stoneSlotIndex, out selectedStone))
        {
            Inventory.Instance.SetSelectItem(selectedStone);
        }
    }

    public void SlotClick() // 조디악 슬롯에서 onClick이벤트로 실행됨. 조디악 슬롯 내용을 변경한다.
    {

    }
}

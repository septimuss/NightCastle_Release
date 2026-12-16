using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BibleSlot : MonoBehaviour, ISelectHandler
{
    public static event Action<int> OnBibleSlotSelectedForEquip;

    public int bibleSlotIndex;
    public Image bibleImage;
    public Item selectedBible;
    void ISelectHandler.OnSelect(BaseEventData eventData)
    {
        // 커서 위치의 아이템 정보를 얻는다.
        if (DataBase.Instance.inventoryItems.TryGetValue(bibleSlotIndex, out selectedBible))
        {
            Inventory.Instance.SetSelectItem(selectedBible);
        }
    }

    public void BibleSlotClick()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;

        for (int i = 0; i < Inventory.Instance.bibleSlots.Length; i++)
        {
            if (this == Inventory.Instance.bibleSlots[i])
            {
                for (int j = 0; j < DataBase.Instance.equippedBible.Length; j++)
                {
                    // 이미 해당 bible을 장비하고 있는 상태라면 해제하고 equipable은 false로 한다.
                    if (DataBase.Instance.equippedBible[j].itemId == bibleSlotIndex)
                    {
                        if (gate != null && gate.IsActive && (gate.BlockBibleUnequip || !gate.CanClickBibleSlot(bibleSlotIndex, true)))
                        {
                            return;
                        }

                        DataBase.Instance.UnEquipBible(j);
                        Inventory.Instance.bibleEquipSlots[j].equipedbibleImage.gameObject.SetActive(false);
                        bibleImage.color = new Color32(255, 255, 255, 255);
                        SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
                        // 호출된 슬롯을 재선택해주고 함수를 종료한다.
                        Inventory.Instance.SetSelectSlot(gameObject);
                        return;
                    }
                }

                if (gate != null && gate.IsActive && !gate.CanClickBibleSlot(bibleSlotIndex, false))
                {
                    return;
                }

                if (DataBase.Instance.inventoryItems.TryGetValue(bibleSlotIndex, out Item clickedBible))
                {
                    selectedBible = clickedBible;
                    Inventory.Instance.SetSelectItem(clickedBible);
                }

                // equipable라면 어디 장비할지 결정하기 위해 bibleEquipSlot으로 보낸다. 
                Inventory.Instance.SetSelectSlot(Inventory.Instance.bibleEquipDefaultSlotObj);
                // 호출한 BibleSlot을 저장해둔다, 장착이 끝나면 여기로 돌려보냄.
                Inventory.Instance.selectedBibleSlot = this;
                bibleImage.color = new Color32(125, 125, 125, 255);
                SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
                OnBibleSlotSelectedForEquip?.Invoke(bibleSlotIndex);
            }
        }
        // 선택된 바이블이 없으면 패스
        /*if (selectedBible != null)
        {
            if(_equpiedBible != null && _equpiedBible == selectedBible)
            {
                return;
            }
            else
            {

                Inventory.Instance.ShowBibleSlotItem();
                Inventory.Instance.SetSelectDefaultSlot();
            }
        }*/
    }
}

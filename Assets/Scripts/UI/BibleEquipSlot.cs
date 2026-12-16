using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BibleEquipSlot : MonoBehaviour
{
    public static event Action<int, int> OnBibleEquipped;

    public int bibleEquipSlotIndex;
    public Image equipedbibleImage;
    public Item equipedBible;

    public void BibleEquipSlotClick()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanClickBibleEquipSlot())
        {
            return;
        }

        for (int i = 0; i < Inventory.Instance.bibleEquipSlots.Length; i++)
        {
            if (this == Inventory.Instance.bibleEquipSlots[i])
            {
                // 초기화 할떄 new item을 equippedBible에 넣기때문에, itemName값이 실재로 있는지를 체크해야한다. (빈칸이면 없음)
                if (DataBase.Instance.equippedBible[i].itemType == EItemType.bible)
                {
                    equipedBible = DataBase.Instance.equippedBible[i];
                    for (int j = 0; j < Inventory.Instance.bibleSlots.Length; j++)
                    {
                        // 장비하고 나서 원래 있던 바이블은 장비 해제 (slot에서도 비활성해제)
                        if(equipedBible.itemId == Inventory.Instance.bibleSlots[j].bibleSlotIndex)
                        {
                            DataBase.Instance.UnEquipBible(i);
                            Inventory.Instance.bibleSlots[j].bibleImage.color = new Color32(255, 255, 255, 255);
                        }
                    }
                }
                SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
                Item itemToEquip = Inventory.Instance.selectedItem;
                DataBase.Instance.EquipBible(itemToEquip, i);
                equipedbibleImage.sprite = Parser.Instance.GetSprite(itemToEquip.itemSprite, Parser.Instance.itemSprites);
                if (!equipedbibleImage.gameObject.activeInHierarchy)
                {
                    equipedbibleImage.gameObject.SetActive(true);
                }
                // 
                if (Inventory.Instance.selectedBibleSlot != null)
                {
                    Inventory.Instance.SetSelectSlot(Inventory.Instance.selectedBibleSlot.gameObject);
                }
                OnBibleEquipped?.Invoke(i, itemToEquip != null ? itemToEquip.itemId : 0);
            }
        }
    }
}

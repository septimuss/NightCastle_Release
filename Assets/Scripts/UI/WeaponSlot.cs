using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class WeaponSlot : MonoBehaviour, ISelectHandler
{
    public int weaponSlotIndex;
    public Image weaponImage;
    public Item selectedWeapon;
    public TextMeshProUGUI weaponName;

    void ISelectHandler.OnSelect(BaseEventData eventData)
    {
        // 커서 위치의 아이템 정보를 얻는다.
        if (DataBase.Instance.inventoryItems.TryGetValue(weaponSlotIndex, out selectedWeapon))
        {
            Inventory.Instance.SetSelectItem(selectedWeapon);
        }
    }

    public void WeaponSlotClick()
    {
        if(DataBase.Instance.equippedWeapon == selectedWeapon)
        {
            return;
        }
        SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
        DataBase.Instance.EquipWeapon(selectedWeapon);
        DataBase.Instance.ChangeAnimationLayer();
        Inventory.Instance.ShowWeaponSlotItem();
    }
}

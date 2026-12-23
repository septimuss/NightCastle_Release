using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WeaponLoadoutStrip : MonoBehaviour
{
    private const string ColorUp = "#6BFF7B";
    private const string ColorDown = "#FF6B6B";
    private const string ColorNeutral = "#B0B8C8";

    [Header("Interactive Slots (0: Main, 1: Sub)")]
    [SerializeField] private Button[] slotButtons = new Button[2];
    [SerializeField] private GameObject[] slotHighlights = new GameObject[2];

    [Header("Main Card")]
    [SerializeField] private TMP_Text mainHeaderText;
    [SerializeField] private Image mainIconImage;
    [SerializeField] private TMP_Text mainNameText;

    [Header("Sub Card")]
    [SerializeField] private TMP_Text subHeaderText;
    [SerializeField] private Image subIconImage;
    [SerializeField] private TMP_Text subNameText;

    [Header("Summary & Help")]
    [SerializeField] private TMP_Text statSummaryText;
    [SerializeField] private TMP_Text helpText;

    private Action<int> onSlotSelectedCallback;
    private Action<int> onSlotClickedCallback;
    private bool initialized;

    public void Initialize(Action<int> onSlotSelected, Action<int> onSlotClicked)
    {
        onSlotSelectedCallback = onSlotSelected;
        onSlotClickedCallback = onSlotClicked;

        if (initialized)
        {
            return;
        }

        if (slotButtons != null)
        {
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int capturedIndex = i;
                Button btn = slotButtons[i];
                if (btn == null)
                {
                    continue;
                }

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => onSlotClickedCallback?.Invoke(capturedIndex));

                MenuTabButtonView selectRelay = btn.GetComponent<MenuTabButtonView>();
                if (selectRelay == null)
                {
                    selectRelay = btn.gameObject.AddComponent<MenuTabButtonView>();
                }
                selectRelay.Configure(capturedIndex, HandleSlotSelected, HandleSlotDeselected);
            }

            if (slotButtons.Length >= 2 && slotButtons[0] != null && slotButtons[1] != null)
            {
                slotButtons[0].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = slotButtons[1],
                    selectOnRight = slotButtons[1],
                    selectOnUp = null,
                    selectOnDown = null
                };

                slotButtons[1].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = slotButtons[0],
                    selectOnRight = slotButtons[0],
                    selectOnUp = null,
                    selectOnDown = null
                };
            }
        }

        ClearHighlights();
        initialized = true;
    }

    public void SetSlotSelectionMode(bool active)
    {
        if (!active)
        {
            ClearHighlights();
        }
    }

    public GameObject GetDefaultSlotObject()
    {
        if (slotButtons == null || slotButtons.Length == 0 || slotButtons[0] == null)
        {
            return null;
        }

        return slotButtons[0].gameObject;
    }

    public void Refresh(Item previewMainWeapon)
    {
        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;

        if (mainHeaderText != null)
        {
            mainHeaderText.text = MenuDetailPanel.GetLocalized("LABEL_MAIN_WEAPON", "MAIN");
        }

        if (subHeaderText != null)
        {
            subHeaderText.text = MenuDetailPanel.GetLocalized("LABEL_SUB_WEAPON", "SUB");
        }

        if (helpText != null)
        {
            helpText.text = MenuDetailPanel.GetLocalized("TXT_MENU_WEAPON_HELP", "Select a slot to equip the weapon.");
        }

        Item mainWeapon = db != null ? db.equippedWeapon : null;
        Item subWeapon = db != null ? db.subEquippedWeapon : null;

        BindSlot(mainWeapon, mainIconImage, mainNameText, parser);
        BindSlot(subWeapon, subIconImage, subNameText, parser);

        if (statSummaryText != null && db != null)
        {
            string lblAtk = MenuDetailPanel.GetLocalized("LABEL_ATK", "ATK");
            string lblDef = MenuDetailPanel.GetLocalized("LABEL_DEF", "DEF");

            if (previewMainWeapon != null && previewMainWeapon.itemId != 0)
            {
                var preview = db.PreviewWeaponEquipStats(previewMainWeapon);
                int curAtk = preview.newAtk - preview.deltaAtk;
                int curDef = preview.newDef - preview.deltaDef;
                string atkColor = preview.deltaAtk > 0 ? ColorUp : (preview.deltaAtk < 0 ? ColorDown : ColorNeutral);
                string defColor = preview.deltaDef > 0 ? ColorUp : (preview.deltaDef < 0 ? ColorDown : ColorNeutral);

                statSummaryText.text =
                    $"{lblAtk}  {curAtk} → <color={atkColor}>{preview.newAtk}</color>     " +
                    $"{lblDef}  {curDef} → <color={defColor}>{preview.newDef}</color>";
            }
            else
            {
                int curAtk = db.playerStats.atk;
                int curDef = db.playerStats.def;
                statSummaryText.text =
                    $"{lblAtk}  {curAtk} → <color={ColorNeutral}>{curAtk}</color>     " +
                    $"{lblDef}  {curDef} → <color={ColorNeutral}>{curDef}</color>";
            }
        }
    }

    private void HandleSlotSelected(int slotIndex)
    {
        if (slotHighlights != null)
        {
            for (int i = 0; i < slotHighlights.Length; i++)
            {
                if (slotHighlights[i] != null)
                {
                    slotHighlights[i].SetActive(i == slotIndex);
                }
            }
        }

        onSlotSelectedCallback?.Invoke(slotIndex);
    }

    private void HandleSlotDeselected(int slotIndex)
    {
        if (slotHighlights != null && slotIndex >= 0 && slotIndex < slotHighlights.Length && slotHighlights[slotIndex] != null)
        {
            slotHighlights[slotIndex].SetActive(false);
        }
    }

    private void ClearHighlights()
    {
        if (slotHighlights == null)
        {
            return;
        }

        for (int i = 0; i < slotHighlights.Length; i++)
        {
            if (slotHighlights[i] != null)
            {
                slotHighlights[i].SetActive(false);
            }
        }
    }

    private static void BindSlot(Item weapon, Image iconImage, TMP_Text nameText, Parser parser)
    {
        bool hasWeapon = weapon != null && weapon.itemId != 0;

        if (iconImage != null)
        {
            Sprite spr = hasWeapon && parser != null && parser.itemSprites != null
                ? parser.GetSprite(weapon.itemSprite, parser.itemSprites)
                : null;
            iconImage.sprite = spr;
            iconImage.gameObject.SetActive(hasWeapon && spr != null);
        }

        if (nameText != null)
        {
            if (hasWeapon)
            {
                nameText.text = MenuDetailPanel.GetLocalized(weapon.itemName.ToString(), weapon.itemSubType.ToString());
            }
            else
            {
                nameText.text = "-";
            }
        }
    }
}

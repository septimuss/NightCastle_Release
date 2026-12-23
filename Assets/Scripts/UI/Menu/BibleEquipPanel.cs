using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BibleEquipPanel : MonoBehaviour
{
    [SerializeField] private Button[] directionButtons = new Button[4];
    [SerializeField] private Image[] equippedIconImages = new Image[4];
    [SerializeField] private TMP_Text helpText;

    private Action<int> onSlotClicked;
    private bool bound;

    public void Initialize(Action<int> onDirectionSlotClicked)
    {
        onSlotClicked = onDirectionSlotClicked;
        if (bound || directionButtons == null)
        {
            return;
        }

        for (int i = 0; i < directionButtons.Length; i++)
        {
            int capturedIndex = i;
            Button btn = directionButtons[i];
            if (btn == null)
            {
                continue;
            }

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => onSlotClicked?.Invoke(capturedIndex));
        }

        bound = true;
    }

    public void RefreshDisplay()
    {
        if (helpText != null)
        {
            helpText.text = MenuDetailPanel.GetLocalized("TXT_MENU_BIBLE_HELP", "Attach the Bible to a directional key slot.");
        }

        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;
        if (db == null || db.equippedBible == null || equippedIconImages == null)
        {
            return;
        }

        int count = Mathf.Min(db.equippedBible.Length, equippedIconImages.Length);
        for (int i = 0; i < count; i++)
        {
            Image iconImg = equippedIconImages[i];
            if (iconImg == null)
            {
                continue;
            }

            Item bible = db.equippedBible[i];
            if (bible != null && bible.itemId != 0 && bible.itemType == EItemType.bible)
            {
                Sprite spr = parser != null && parser.itemSprites != null
                    ? parser.GetSprite(bible.itemSprite, parser.itemSprites)
                    : null;
                iconImg.sprite = spr;
                iconImg.gameObject.SetActive(spr != null);
            }
            else
            {
                iconImg.gameObject.SetActive(false);
            }
        }
    }

    public void CollectSlotRects(List<RectTransform> buffer)
    {
        if (buffer == null)
        {
            return;
        }

        buffer.Clear();
        if (directionButtons == null)
        {
            return;
        }

        for (int i = 0; i < directionButtons.Length; i++)
        {
            if (directionButtons[i] == null) continue;
            RectTransform rt = directionButtons[i].GetComponent<RectTransform>();
            if (rt != null)
            {
                buffer.Add(rt);
            }
        }
    }

    public GameObject GetDefaultSlotObject()
    {
        if (directionButtons == null || directionButtons.Length == 0 || directionButtons[0] == null)
        {
            return null;
        }

        return directionButtons[0].gameObject;
    }
}

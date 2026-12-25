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

    private Item preview;
    private bool choosingDirection;
    private bool tutorial;
    private bool expanded;
    private float extraHeight;

    private static bool TutorialActive()
    {
        var gate = TutorialManager.ActiveInputGate;
        return gate != null && gate.IsActive;
    }

    private void LateUpdate()
    {
        if (tutorial != TutorialActive()) DrawHelp();
    }

    private void OnDisable()
    {
        preview = null;
        choosingDirection = false;
        SetExpanded(false);
    }

    public void Preview(Item item, bool choosing)
    {
        preview = item;
        choosingDirection = choosing;
        DrawHelp();
    }

    private void DrawHelp()
    {
        tutorial = TutorialActive();
        if (helpText == null) return;
        string lines = "";
        if (!tutorial && !choosingDirection && preview != null && preview.itemType == EItemType.bible)
            lines = BibleAbilityTextFormatter.Lines(preview.itemId, DataBase.Instance.GetBibleLevel(preview.itemId));
        helpText.enableAutoSizing = false;
        helpText.fontSize = 57f;
        helpText.richText = true;
        helpText.raycastTarget = false;
        helpText.text = lines.Length == 0
            ? MenuDetailPanel.GetLocalized("TXT_MENU_BIBLE_HELP", "Attach the Bible to a directional key slot.")
            : lines;
        SetExpanded(lines.Contains("\n"));
    }

    // Preserve the bottom edge. Only move the lower slot when the designed
    // footer does not already reserve two lines. Up, Right, Down, Left.
    private void SetExpanded(bool value)
    {
        if (expanded == value || helpText == null) return;
        var rect = helpText.rectTransform;
        if (value)
            extraHeight = Mathf.Max(0f, helpText.GetPreferredValues("Ag\nAg").y + 8f - rect.rect.height);
        float delta = value ? extraHeight : -extraHeight;
        rect.offsetMax += Vector2.up * delta;
        if (directionButtons != null && directionButtons.Length == 4)
        {
            for (int i = 1; i < 4; i++)
                if (directionButtons[i] != null)
                    ((RectTransform)directionButtons[i].transform).anchoredPosition +=
                        Vector2.up * delta * (i == 2 ? 1f : 0.5f);
        }
        expanded = value;
    }

    public void RefreshDisplay()
    {
        DrawHelp();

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

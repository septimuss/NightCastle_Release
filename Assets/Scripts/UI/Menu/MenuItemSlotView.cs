using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuItemSlotView : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    private static readonly Color32 NormalIconColor = new Color32(255, 255, 255, 255);
    private static readonly Color32 DimmedIconColor = new Color32(125, 125, 125, 255);

    [SerializeField] private Button button;
    [SerializeField] private Image frameImage;
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject selectedHighlight;
    [SerializeField] private Image badgeIcon;
    [SerializeField] private Image dimOverlay;

    private Action<MenuItemSlotView> onSelectedCallback;
    private Action<MenuItemSlotView> onClickedCallback;
    private bool clickBound;

    public Button Button => button;
    public Item BoundItem { get; private set; }
    public int BoundItemId => BoundItem != null ? BoundItem.itemId : 0;
    public bool IsOwned { get; private set; }

    private void Awake()
    {
        EnsureClickBinding();
        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(false);
        }
    }

    private void EnsureClickBinding()
    {
        if (clickBound)
        {
            return;
        }

        if (button == null)
        {
            TryGetComponent(out button);
        }

        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
            button.onClick.AddListener(HandleClick);
            clickBound = true;
        }
    }

    public void Bind(
        Item item,
        Sprite icon,
        bool isOwned,
        Sprite equipBadgeSprite,
        bool isDimmed,
        Action<MenuItemSlotView> onSelected,
        Action<MenuItemSlotView> onClicked)
    {
        EnsureClickBinding();

        BoundItem = item;
        IsOwned = isOwned;
        onSelectedCallback = onSelected;
        onClickedCallback = onClicked;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.gameObject.SetActive(isOwned && icon != null);
            iconImage.color = isDimmed ? DimmedIconColor : NormalIconColor;
        }

        if (dimOverlay != null)
        {
            dimOverlay.gameObject.SetActive(isDimmed);
        }

        if (badgeIcon != null)
        {
            bool hasBadge = isOwned && equipBadgeSprite != null;
            badgeIcon.sprite = hasBadge ? equipBadgeSprite : null;
            badgeIcon.gameObject.SetActive(hasBadge);
        }
    }

    internal static Sprite GetItemSprite(Parser parser, Item item)
    {
        if (parser == null || parser.itemSprites == null || item == null || string.IsNullOrEmpty(item.itemSprite))
        {
            return null;
        }

        return parser.GetSprite(item.itemSprite, parser.itemSprites);
    }

    public void SetDimmed(bool isDimmed)
    {
        if (iconImage != null)
        {
            iconImage.color = isDimmed ? DimmedIconColor : NormalIconColor;
        }

        if (dimOverlay != null)
        {
            dimOverlay.gameObject.SetActive(isDimmed);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(true);
        }

        onSelectedCallback?.Invoke(this);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(false);
        }
    }

    private void HandleClick()
    {
        onClickedCallback?.Invoke(this);
    }
}

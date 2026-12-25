using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(MenuItemSlotView))]
public sealed class BibleLabFocus : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private TMP_Text levelText;
    public void SetLevel(int level) =>
        levelText.text = level == 10 ? "MAX" : level < 1 || level > 10 ? "?" : level.ToString();

    // Button selection runs MenuItemSlotView.OnSelect for both pointer and pad.
    public void OnPointerEnter(PointerEventData data)
    {
        var button = GetComponent<MenuItemSlotView>().Button;
        if (button.IsInteractable() && EventSystem.current != null && !EventSystem.current.alreadySelecting)
            button.Select();
    }
}

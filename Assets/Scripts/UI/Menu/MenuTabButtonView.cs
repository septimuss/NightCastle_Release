using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuTabButtonView : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    private int tabIndex;
    private Action<int> onSelectedCallback;
    private Action<int> onDeselectedCallback;

    public void Configure(int index, Action<int> onSelected, Action<int> onDeselected = null)
    {
        tabIndex = index;
        onSelectedCallback = onSelected;
        onDeselectedCallback = onDeselected;
    }

    public void OnSelect(BaseEventData eventData)
    {
        onSelectedCallback?.Invoke(tabIndex);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        onDeselectedCallback?.Invoke(tabIndex);
    }
}

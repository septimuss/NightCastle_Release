using UnityEngine;
using UnityEngine.UI;

public class MapCell : PoolAble
{
    [HideInInspector] public RectTransform rectTransform;
    [HideInInspector] public Image cellImage;

    [Header("Cell Sides")]
    public Image northSide;
    public Image eastSide;
    public Image southSide;
    public Image westSide;

    public Image icon;

    void Awake()
    {
        TryGetComponent(out rectTransform);
        TryGetComponent(out cellImage);
    }

    public void ResetCell()
    {
        // 모든 사이드 비활성화
        northSide.gameObject.SetActive(false);
        eastSide.gameObject.SetActive(false);
        southSide.gameObject.SetActive(false);
        westSide.gameObject.SetActive(false);

        // 아이콘 비활성화
        icon.gameObject.SetActive(false);
    }
}
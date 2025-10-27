using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ItemDisplay : MonoBehaviour
{
    public Image itemIcon;
    public TMP_Text itemName;
    public TMP_Text itemDesc;
    public Button closeBtn;
    [SerializeField] private float canvasFadeDuration;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        TryGetComponent(out canvasGroup);
        canvasGroup.alpha = 0f;
    }
    private void ResetItem()
    {
        itemIcon.sprite = null;
        itemName.text = "";
        itemDesc.text = "";
    }

#nullable enable
    Action? mItemGetEndAction;
    // ItemInfo에서 아이템 데이터를 인자로 받는다.
    // 실제 연출에 관한 부분은 여기서 총괄. ItemInfo에서는 관여하지 않음.
    public void ItemDisplaySetting(Sprite _icon, string _name, string _desc, Action? action = null)
    {
        canvasGroup.alpha = 0f;
        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("UI");
        InGameUIManager.Instance.ToggleBox(true, true, 0f, 1f);
        itemIcon.sprite = _icon;
        itemName.text = _name;
        itemDesc.text = _desc;
        mItemGetEndAction = action;
        StartCoroutine(CanvasFade(true));
    }

    // 나중에 fade 연출 추가할 것
    private IEnumerator CloseButtonActive()
    {
        yield return new WaitForSecondsRealtime(2f);
        closeBtn.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(0.5f);
        canvasGroup.interactable = true;
        closeBtn.Select();
    }
    public void OnClose()
    {
        canvasGroup.interactable = false;
        StartCoroutine(CanvasFade(false));
    }
    private IEnumerator CanvasFade(bool _enable)
    {
        float process = 0f;
        while(process < 1f)
        {
            process += Time.unscaledDeltaTime / canvasFadeDuration;
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, _enable ? 1f : 0f, process);
            yield return null;
        }
        if (!_enable)
        {
            ResetItem();
            closeBtn.gameObject.SetActive(false);
            InGameUIManager.Instance.ToggleBox(false, true, 0f, 1f);
            InputManager.Instance.SwitchActionMap("Player");
            DataBase.Instance.PauseGame(false);
            mItemGetEndAction?.Invoke();
        }
        else
        {
            SoundManager.Instance.PlaySound2D("getUnique", 0f, false, SoundType.SFX);
            StartCoroutine(CloseButtonActive());
        }
    }
}

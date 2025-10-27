using Asset.Scripts.Manager;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.UI;

public class InnManager : MonoBehaviour
{
    [SerializeField] private CanvasGroup allCanvas;
    [SerializeField] private float fadeDuration;
    [SerializeField] private float waitDuration;
    [SerializeField] private Button restButton;
    [SerializeField] private GameObject menuBox;
    [SerializeField] private CanvasGroup menuCanvas;
    [SerializeField] private TMP_Text restText;
    [SerializeField] private TMP_Text stayText;
    [SerializeField] private TMP_Text leaveText;
    [SerializeField] private TMP_Text top;

    [Header("Dialog")]
    [SerializeField] private int first;
    [SerializeField] private int hello;
    [SerializeField] private int bye;
    [SerializeField] private int last;

    private string popupString;
    private void Awake()
    {
        restText.text = Parser.Instance.FindStringByEnum("BTN_INN_REST");
        stayText.text = Parser.Instance.FindStringByEnum("BTN_INN_STAY");
        leaveText.text = Parser.Instance.FindStringByEnum("BTN_LEAVE");
        top.text = Parser.Instance.FindStringByEnum("TXT_INN_TOP");
    }
    private void Start()
    {
        DataBase.Instance.staminaManager.SwitchStaminaRegen(false);
        menuBox.SetActive(false);
        var interaction = DataBase.Instance.interactions.Find(x => x.id == first);
        if (interaction != null)
        {
            if (WorldTime.WorldTime.Instance.LastdayCheck())
            {
                StartCoroutine(WaitForDialog(waitDuration, last, InitShop));
            }
            else
            {
                StartCoroutine(WaitForDialog(waitDuration, hello, InitShop));
            }

        }
        else
        {
            if (DataBase.Instance.IsShopOpened("inn"))
            {
                interaction = new Interaction();
                interaction.id = first;
                interaction.active = false;
                interaction.loop = false;
                if (DataBase.Instance.interactions.Find(x => x.id == first) == null)
                {
                    DataBase.Instance.interactions.Add(interaction);
                }
                StartCoroutine(WaitForDialog(waitDuration, first, InitShop));
            }
        }
    }
#nullable enable
    private IEnumerator WaitForDialog(float _wait, int _dialogid, Action? _action = null)
    {
        if (_dialogid != 0)
        {
            yield return new WaitForSecondsRealtime(_wait);
            DialogUI.Instance.DialogDataGenerete(_dialogid, false, _action);
            DialogUI.Instance.ShowDialog();
        }
        else
        {
            yield return new WaitForSecondsRealtime(_wait);
            _action?.Invoke();
        }
    }

    public void OnStay()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_INN_QUESTION_STAY");
        menuCanvas.interactable = false;
        PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
            .PopupType(PopupType.select)
            .SetMessage(popupString)
            .OnYes(OnStayYes)
            .OnNo(OnStayNo)
            .Show();
    }

    private void OnStayYes()
    {
        menuBox.SetActive(false);
        StartCoroutine(WaitForDialog(waitDuration, 0, Stay));
        PopupUI.Instance.ResetPopup();
    }
    private void OnStayNo()
    {
        // 캔버스 상호작용 다시 활성화
        menuCanvas.interactable = true;
        // InitShop() 함수 호출로 버튼 다시 선택
        InitShop();
        // PopupUI 인스턴스 초기화
        PopupUI.Instance.ResetPopup();
    }
    private void Stay()
    {
        DataBase.Instance.FullHeal();
        FadeIn(fadeDuration, StayAction);
    }
    private void StayAction()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_INN_SAVED");
        DataBase.Instance.SaveToJson();
        PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
            .PopupType(PopupType.message)
            .SetMessage(popupString)
            .OnClose(OnStayResult)
            .Show();
    }
    private void OnStayResult()
    {
        FadeOut(fadeDuration, OnLeave);
        PopupUI.Instance.ResetPopup();
    }

    public void OnRest()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_INN_QUESTION");
        menuCanvas.interactable = false;
        PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
            .PopupType(PopupType.select)
            .SetMessage(popupString)
            .OnYes(OnRestYes)
            .OnNo(OnRestNo)
            .Show();
    }

    private void OnRestYes()
    {
        menuBox.SetActive(false);
        StartCoroutine(WaitForDialog(waitDuration, 0, Rest));
        PopupUI.Instance.ResetPopup();
    }
    private void OnRestNo()
    {
        menuCanvas.interactable = true; // 캔버스 상호작용 복원
        InitShop();
        PopupUI.Instance.ResetPopup();
    }

    private void Rest()
    {
        FadeIn(fadeDuration, RestAction);
    }
    private void RestAction()
    {
        if (DataBase.Instance.LevelUpCheck())
        {
            DataBase.Instance.LevelUp();
            DataBase.Instance.FullHeal();
            popupString = Parser.Instance.FindStringByEnum("TXT_LEVEL_UP_RESULT");
            PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
                .PopupType(PopupType.message)
                .SetMessage(popupString)
                .OnClose(OnRestResult)
                .Show();
        }
        else
        {
            DataBase.Instance.FullHeal();
            popupString = Parser.Instance.FindStringByEnum("TXT_INN_SAVED");
            PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
                .PopupType(PopupType.message)
                .SetMessage(popupString)
                .OnClose(OnRestResult)
                .Show();
        }
    }
    private void OnRestResult()
    {
        FadeOut(fadeDuration, RestResult);

    }
    private void RestResult()
    {
        WorldTime.WorldTime.Instance.NextMorning();
        DataBase.Instance.SaveToJson();
        PopupUI.Instance.ResetPopup();
        menuCanvas.interactable = true; // 캔버스 상호작용 복원
        StartCoroutine(WaitForDialog(waitDuration, 0, OnLeave));
    }
    public void OnLeave()
    {
        menuCanvas.interactable = false;
        menuBox.SetActive(false);
        InGameUIManager.Instance.tutorialTextManager.PrepareTutorial(WorldTime.WorldTime.Instance.currentTime.days);
        StartCoroutine(WaitForDialog(waitDuration, bye, Leave));
    }
    private void Leave()
    {
        LoadingSceneController.Instance.LoadScene("Chapel", LeaveToGame);
    }
    private void LeaveToGame()
    {
        Vector2 playerPos = Parser.Instance.innPos;
        DataBase.Instance.CreatePlayerCharacter(playerPos);
        WorldTime.WorldTime.Instance.StartWorldTime();
        InGameUIManager.Instance.UISetActive(true);
        InputManager.Instance.LoadCurrentActionMap();
        DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
        InGameUIManager.Instance.dayDisplay.DayDisplay();
        InGameUIManager.Instance.tutorialTextManager.ShowPreparedTutorialForced();
    }
    private void InitShop()
    {
        menuCanvas.interactable = true;
        menuBox.SetActive(true);
        restButton.Select();
    }
    public void FadeIn(float fadeOutTime, Action? nextEvent = null)
    {
        StartCoroutine(CoFadeIn(fadeOutTime, nextEvent));
    }
    public void FadeOut(float fadeOutTime, Action? nextEvent = null)
    {
        StartCoroutine(CoFadeOut(fadeOutTime, nextEvent));
    }
    // 투명 -> 불투명
    IEnumerator CoFadeIn(float fadeOutTime, Action? nextEvent = null)
    {
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            allCanvas.alpha = Mathf.Lerp(1.0f, 0.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }

    // 불투명 -> 투명
    IEnumerator CoFadeOut(float fadeOutTime, Action? nextEvent = null)
    {
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            allCanvas.alpha = Mathf.Lerp(0.0f, 1.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }
}

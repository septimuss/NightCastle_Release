using Asset.Scripts.Manager;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.EventSystems;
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
    [SerializeField] private SaveSlotUI saveSlotUI;
    [SerializeField] private ShopNpcController shopNpcController;

    [Header("Dialog")]
    [SerializeField] private string dialogContextKey = "Venka";
    [SerializeField] private int first;
    [SerializeField] private int hello;
    [SerializeField] private int bye;
    [SerializeField] private int last;

    private string popupString;
    private int pendingSaveSlot;
    private enum LastDayRestState { None, Confirming, Fading, Completed }
    private LastDayRestState lastDayRestState;
    private void Awake()
    {
        restText.text = Parser.Instance.FindStringByEnum("BTN_INN_REST");
        stayText.text = Parser.Instance.FindStringByEnum("BTN_INN_STAY");
        leaveText.text = Parser.Instance.FindStringByEnum("BTN_LEAVE");
        top.text = Parser.Instance.FindStringByEnum("TXT_INN_TOP");
    }
    private void Start()
    {
        EnsureSaveSlotUI();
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
        yield return new WaitForSecondsRealtime(_wait);
        shopNpcController.SetTalking(true);
        NPCDialogManager.ShowUIDialog(_dialogid, false, _action, dialogContextKey);
    }

    public void OnStay()
    {
        if (lastDayRestState != LastDayRestState.None) return;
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
        PopupUI.Instance.ResetPopup();
        StartCoroutine(OpenSaveSlotNextFrame(BeginStay));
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
        bool saved = DataBase.Instance.TrySaveToJson(pendingSaveSlot);
        ShowSaveResult(saved, OnStayResult, OnStaySaveFailed);
    }
    private void OnStayResult()
    {
        FadeOut(fadeDuration, OnLeave);
        PopupUI.Instance.ResetPopup();
    }

    private void OnStaySaveFailed()
    {
        PopupUI.Instance.ResetPopup();
        FadeOut(fadeDuration, InitShop);
    }

    public void OnRest()
    {
        if (lastDayRestState != LastDayRestState.None) return;
        if (!DataBase.Instance.demo && WorldTime.WorldTime.Instance.LastdayCheck())
        {
            lastDayRestState = LastDayRestState.Confirming;
            menuCanvas.interactable = false;
            PopupUI.Instance.SetCanvas(menuCanvas)
                .PopupType(PopupType.select)
                .SetMessage(Parser.Instance.FindStringByEnum("TXT_INN_QUESTION_LASTDAY"))
                .OnYes(OnLastDayRestYes)
                .OnNo(OnLastDayRestNo)
                .Show();

            return;
        }
        popupString = Parser.Instance.FindStringByEnum("TXT_INN_QUESTION");
        menuCanvas.interactable = false;
        PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
            .PopupType(PopupType.select)
            .SetMessage(popupString)
            .OnYes(OnRestYes)
            .OnNo(OnRestNo)
            .Show();
    }

    private void OnLastDayRestYes()
    {
        if (lastDayRestState != LastDayRestState.Confirming) return;
        lastDayRestState = LastDayRestState.Fading;
        // YesResult가 팝업을 숨긴 뒤 호출하므로 ResetPopup이 캔버스 복원 참조도 해제한다.
        PopupUI.Instance.ResetPopup();
        menuBox.SetActive(false);
        menuCanvas.interactable = false;
        allCanvas.interactable = false;
        EventSystem.current?.SetSelectedGameObject(null);
        FadeIn(fadeDuration, CompleteLastDayRest);
    }

    private void CompleteLastDayRest()
    {
        if (lastDayRestState != LastDayRestState.Fading) return;
        lastDayRestState = LastDayRestState.Completed;
        WorldTime.WorldTime.Instance.NextMorning();
        WorldTime.WorldTime.Instance.TryEndExpiredPeriod(skipFieldSequence: true);
    }

    private void OnLastDayRestNo()
    {
        if (lastDayRestState != LastDayRestState.Confirming) return;
        lastDayRestState = LastDayRestState.None;
        OnRestNo();
    }

    private void OnRestYes()
    {
        PopupUI.Instance.ResetPopup();
        StartCoroutine(OpenSaveSlotNextFrame(BeginRest));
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
            CompleteRestAndSave();
        }
    }
    private void OnRestResult()
    {
        PopupUI.Instance.ResetPopup();
        StartCoroutine(CompleteRestNextFrame());
    }

    private IEnumerator CompleteRestNextFrame()
    {
        yield return null;
        CompleteRestAndSave();
    }

    private void CompleteRestAndSave()
    {
        WorldTime.WorldTime.Instance.NextMorning();
        bool saved = DataBase.Instance.TrySaveToJson(pendingSaveSlot);
        ShowSaveResult(saved, OnRestSaved, OnRestSaveFailed);
    }

    private void OnRestSaved()
    {
        PopupUI.Instance.ResetPopup();
        // 저장 결과를 확인한 뒤에도 숙박 암전을 유지한 채 기존 엔딩으로 전환한다.
        if (WorldTime.WorldTime.Instance.TryEndExpiredPeriod(skipFieldSequence: true))
        {
            allCanvas.interactable = false;
            return;
        }
        FadeOut(fadeDuration, () => StartCoroutine(WaitForDialog(waitDuration, 0, OnLeave)));
    }

    private void OnRestSaveFailed()
    {
        PopupUI.Instance.ResetPopup();
        FadeOut(fadeDuration, InitShop);
    }

    private IEnumerator OpenSaveSlotNextFrame(Action<int> selectedAction)
    {
        // PopupUI가 기존 확인 팝업의 Canvas 상태를 복원한 다음 슬롯 UI가 이를 차단한다.
        yield return null;
        if (!EnsureSaveSlotUI())
        {
            CancelSaveSlotSelection();
            yield break;
        }
        saveSlotUI.Open(
            SaveSlotUIMode.Save,
            menuCanvas,
            selectedAction,
            CancelSaveSlotSelection);
    }

    private bool EnsureSaveSlotUI()
    {
        if (saveSlotUI == null) saveSlotUI = SaveSlotUI.GetOrCreate(this);
        if (saveSlotUI != null) return true;

        Debug.LogError("InnManager could not open SaveSlotUI because the prefab is missing or invalid.", this);
        return false;
    }

    private void BeginStay(int slot)
    {
        pendingSaveSlot = slot;
        menuBox.SetActive(false);
        Stay();
        //StartCoroutine(WaitForDialog(waitDuration, 0, Stay));
    }

    private void BeginRest(int slot)
    {
        pendingSaveSlot = slot;
        menuBox.SetActive(false);
        Rest();
        //StartCoroutine(WaitForDialog(waitDuration, 0, Rest));
    }

    private void CancelSaveSlotSelection()
    {
        pendingSaveSlot = 0;
        menuCanvas.interactable = true;
        menuBox.SetActive(true);
        restButton.Select();
    }

    private void ShowSaveResult(bool saved, Action successAction, Action failureAction)
    {
        string key = saved ? "TXT_INN_SAVED" : "TXT_SAVE_FAILED";
        popupString = Parser.Instance.FindStringByEnum(key);
        if (string.IsNullOrEmpty(popupString))
        {
            popupString = saved ? "Your game has been saved." : "Failed to save the game.";
        }

        if (!saved) Debug.LogError(DataBase.Instance.LastSaveError);
        PopupUI.Instance.SetCanvas(menuCanvas)
            .PopupType(PopupType.message)
            .SetMessage(popupString)
            .OnClose(() =>
            {
                if (saved)
                    successAction?.Invoke();
                else
                    failureAction?.Invoke();
            })
            .Show();
    }

    public void OnLeave()
    {
        shopNpcController.SetSmiling(true);
        if (lastDayRestState != LastDayRestState.None) return;
        menuCanvas.interactable = false;
        menuBox.SetActive(false);
        InGameUIManager.Instance.tutorialTextManager.PrepareTutorial(WorldTime.WorldTime.Instance.currentTime.days);
        StartCoroutine(WaitForDialog(waitDuration, bye, Leave));
    }
    private void Leave()
    {
        shopNpcController.SetTalking(false);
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
        shopNpcController.ResetExpression();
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

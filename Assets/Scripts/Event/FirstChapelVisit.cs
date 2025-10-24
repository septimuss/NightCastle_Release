using System.Collections;
using UI.Popups;
using UnityEngine;

public class FirstChapelVisit : MonoBehaviour
{
    [SerializeField] private GameObject rebecca;
    [SerializeField] private Item bible;
    [SerializeField] private Item stone;

    [Header("EventSetting")]
    [SerializeField] private float startDelay;
    [SerializeField] private float talkDelay;

    [Header("Talk")]
    [SerializeField] private int groupidA;
    [SerializeField] private int groupidB;

    // === Guards ===
    private bool started;                     // EventStart 재호출 방지
    private bool routineRunning;              // 코루틴 재진입 방지
    private bool lastTalkQueued;              // LastTalk 1회 보장
    private bool tutorialShown;               // TutorialPopup 1회 보장
    private Coroutine runningRoutine;         // 현재 실행 중 코루틴 핸들
    private NpcController npcController;

    private void Awake()
    {
        if (rebecca != null)
        {
            rebecca.TryGetComponent(out npcController);
        }
    }
    private void Start()
    {
        if (DataBase.Instance.introClear)
        {
            return;
        }
        npcController.NPCAnimatorSetBool("pray", true);
        string tuto = Parser.Instance.FindStringByEnum("TXT_TUTO_MENU");
        InGameUIManager.Instance.tutorialCanvas.alpha = 0f;
        InGameUIManager.Instance.tutorialText.text = tuto;
        //WorldTime.WorldTime.Instance.TimeStop();
    }

    private void OnDisable()
    {
        // 씬 전환/비활성 시 안전 종료
        if (runningRoutine != null)
        {
            StopCoroutine(runningRoutine);
            runningRoutine = null;
        }
        routineRunning = false;
    }

    public void EventStart()
    {
        if (started) return;                  // 재호출 가드
        started = true;
        npcController.NPCAnimatorSetBool("pray", false);
        DataBase.Instance.PauseGame(true);
        DialogUI.Instance.DialogDataGenerete(groupidA, false, GiveBible);

        // 아이템 참조 안전하게 보정
        if (Parser.Instance.itemDict.TryGetValue(bible.itemId, out Item _bible))
            bible = _bible;
        if (Parser.Instance.itemDict.TryGetValue(stone.itemId, out Item _stone))
            stone = _stone;

        // 코루틴 1개만
        if (runningRoutine != null)
        {
            StopCoroutine(runningRoutine);
            runningRoutine = null;
        }
        runningRoutine = StartCoroutine(FirstChapelCouroutine());
    }

    private IEnumerator FirstChapelCouroutine()
    {
        if (routineRunning) yield break;      // 재진입 방지
        routineRunning = true;

        InGameUIManager.Instance.ToggleBox(false, false, 1f, 3f);
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
        yield return new WaitForSeconds(talkDelay);
        npcController.Rotation();
        InputManager.Instance.SwitchActionMap("UI");
        // 첫 대사 시작 (이 호출이 중복되면 문제가 됨 → 여기서 1회만 보장)
        DialogUI.Instance.ShowDialog();       // 기존: :contentReference[oaicite:2]{index=2}
        Debug.Log("[FirstChapelVisit] ShowDialog (FirstChapelCouroutine)");

        routineRunning = false;
        runningRoutine = null;
    }

    private IEnumerator FadeDuration(float _duration, float _pauseDuration)
    {
        float process = 0f;
        while (process < 1.0f)
        {
            process += Time.deltaTime / _duration;
            InGameUIManager.Instance.tutorialCanvas.alpha = Mathf.Lerp(0.0f, 1.0f, process);
            yield return null;
        }
        yield return new WaitForSeconds(_pauseDuration);

        process = 0f;
        while (process < 1.0f)
        {
            process += Time.deltaTime / _duration;
            InGameUIManager.Instance.tutorialCanvas.alpha = Mathf.Lerp(1.0f, 0.0f, process);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    private void GiveBible()
    {
        // 아이템 지급 1회성: inventory에 이미 있으면 중복 추가 방지(선택)
        if (!DataBase.Instance.inventoryItems.ContainsKey(bible.itemId))
            DataBase.Instance.inventoryItems.Add(bible.itemId, bible);

        Sprite _bibleSpr = Parser.Instance.GetSprite(bible.itemSprite, Parser.Instance.itemSprites);
        string _bibleName = Parser.Instance.FindStringByEnum(bible.itemName.ToString());
        string _bibleDesc = Parser.Instance.FindStringByEnum(bible.itemDesc.ToString());
        InGameUIManager.Instance.ItemUI.ItemDisplaySetting(_bibleSpr, _bibleName, _bibleDesc, GiveStone);
    }

    private void GiveStone()
    {
        if (!DataBase.Instance.inventoryItems.ContainsKey(stone.itemId))
            DataBase.Instance.inventoryItems.Add(stone.itemId, stone);

        Sprite _stoneSpr = Parser.Instance.GetSprite(stone.itemSprite, Parser.Instance.itemSprites);
        string _stoneName = Parser.Instance.FindStringByEnum(stone.itemName.ToString());
        string _stoneDesc = Parser.Instance.FindStringByEnum(stone.itemDesc.ToString());
        InGameUIManager.Instance.ItemUI.ItemDisplaySetting(_stoneSpr, _stoneName, _stoneDesc, LastTalk);
    }

    private void LastTalk()
    {
        if (lastTalkQueued) return;           // 1회 보장
        lastTalkQueued = true;
        InputManager.Instance.SwitchActionMap("UI");
        DialogUI.Instance.DialogDataGenerete(groupidB, true, SaveIntro);
        DialogUI.Instance.ShowDialog();       // 기존: :contentReference[oaicite:3]{index=3}
    }

    private void TutorialPopup()
    {
        if (tutorialShown) return;            // 1회 보장
        tutorialShown = true;
        string popupString = Parser.Instance.FindStringByEnum("TXT_TUTO_BIBLE");
        PopupUI.Instance.PopupType(PopupType.message)
                        .SetMessage(popupString)
                        .OnClose(OnPopupClose)
                        .Show();
    }
    private void SaveIntro()
    {
        DataBase.Instance.introClear = true;
        string popupString = Parser.Instance.FindStringByEnum("TXT_QUESTION_SAVE");
        PopupUI.Instance.PopupType(PopupType.select)
        .SetMessage(popupString)
        .OnYes(OnSaveYes)
        .OnNo(OnPopupClose)
        .Show();
    }
    private void OnSaveYes()
    {
        DataBase.Instance.SaveToJson();
        string popupString = Parser.Instance.FindStringByEnum("TXT_INN_SAVED");
        PopupUI.Instance.PopupType(PopupType.message)
            .SetMessage(popupString)
            .OnClose(OnPopupClose)
            .Show();

    }
    private void OnPopupClose()
    {
        PopupUI.Instance.ResetPopup();
        EventEnd();
    }

    private void EventEnd()
    {
        npcController.NPCAnimatorSetBool("pray", true);
        InGameUIManager.Instance.dayDisplay.CheckDayChange();
        InGameUIManager.Instance.dayDisplay.DayDisplay();
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
        //WorldTime.WorldTime.Instance.StartWorldTime();
        InGameUIManager.Instance.ToggleTutorialText(true);
        StartCoroutine(FadeDuration(2f, 8f));
    }
}

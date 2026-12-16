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

    [Header("Tutorial")]
    [SerializeField] private BibleTutorialController bibleTutorialController = null;

    // === Guards ===
    private bool started;                     // EventStart 재호출 방지
    private bool routineRunning;              // 코루틴 재진입 방지
    private bool lastTalkQueued;              // LastTalk 1회 보장
    private bool bibleTutorialStarted;        // 바이블 실습 1회 보장
    private bool saveIntroStarted;            // SaveIntro 1회 보장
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
        if (npcController != null)
        {
            npcController.NPCAnimatorSetBool("pray", true);
        }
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
        DialogUI.Instance.DialogDataGenerete(groupidB, true, StartBibleTutorial);
        DialogUI.Instance.ShowDialog();       // 기존: :contentReference[oaicite:3]{index=3}
    }

    private void StartBibleTutorial()
    {
        if (bibleTutorialStarted) return;     // 1회 보장
        bibleTutorialStarted = true;

        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            return;
        }

        DataBase db = DataBase.Instance;
        InputManager input = InputManager.Instance;
        Inventory inventory = Inventory.Instance;
        Menu menu = inventory != null && inventory.menu != null
            ? inventory.menu
            : FindFirstObjectByType<Menu>();
        PlayerController playerController = db != null && db.playerController != null
            ? db.playerController
            : (input != null && input.pc != null ? input.pc : FindFirstObjectByType<PlayerController>());

        bool hasTargetBible = db != null &&
                              db.inventoryItems != null &&
                              db.inventoryItems.ContainsKey(BibleTutorialController.TargetBibleId);

        if (db == null || input == null || inventory == null || menu == null || playerController == null || !hasTargetBible)
        {
            Debug.LogWarning("[FirstChapelVisit] 바이블 튜토리얼 필수 참조가 누락되어 저장 흐름으로 안전 폴백합니다.");
            if (TutorialManager.HasInstance)
            {
                TutorialManager.Instance.ForceAbortActiveTutorial();
            }
            EnterSaveFlow();
            return;
        }

        if (bibleTutorialController == null)
        {
            TryGetComponent(out bibleTutorialController);
        }
        if (bibleTutorialController == null)
        {
            bibleTutorialController = gameObject.AddComponent<BibleTutorialController>();
        }

        if (!bibleTutorialController.Begin(menu, playerController, OnBibleTutorialCompleted))
        {
            Debug.LogWarning("[FirstChapelVisit] 바이블 튜토리얼 시작에 실패하여 저장 흐름으로 안전 폴백합니다.");
            if (TutorialManager.HasInstance)
            {
                TutorialManager.Instance.InputGate.ClearGate();
                if (InGameUIManager.HasInstance && InGameUIManager.Instance.TutorialOverlayUI != null)
                {
                    InGameUIManager.Instance.TutorialOverlayUI.Hide();
                }
            }
            EnterSaveFlow();
        }
    }

    private void OnBibleTutorialCompleted()
    {
        EnterSaveFlow();
    }

    private void EnterSaveFlow()
    {
        if (saveIntroStarted) return;         // 1회 보장
        if (this == null || !isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            return;
        }

        saveIntroStarted = true;
        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("UI");
        SaveIntro();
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
        gameObject.SetActive(false);
    }
}

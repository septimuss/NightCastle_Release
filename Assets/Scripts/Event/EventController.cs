using System.Collections;
using UI.Popups;
using UnityEngine;

public class EventController : MonoBehaviour
{
    [Header("객체 설정")]
    [SerializeField] private string shopId;
    [SerializeField] private NpcController npc;
    [Header("Tutorial Popup")]
    [SerializeField] private bool useTutoPopup = false;
    [SerializeField] private string tutoStringId;

    [Header("위치 설정")]
    [SerializeField] private Transform enochMovePos;
    [SerializeField] private Transform npcOutPos;
    [SerializeField] private ObjectMover door; // 닫히거나 열릴 문 오브젝트
    [Header("대화 설정")]
    [SerializeField] private int preBattleDialogGroupId; // 전투 전 대화 그룹 ID
    [SerializeField] private int postBattleDialogGroupId; // 전투 후 대화 그룹 ID
    [Header("타이밍 설정")]
    [SerializeField] private float playerMoveTime = 2f;
    [SerializeField] private float npcMoveTime = 3f;
    [SerializeField] private float dialogDelay = 1f;
    [Header("BGM 설정")]
    [SerializeField] private string eventMusic; // 이벤트 음악
    [SerializeField] private string battleMusic; // 전투 시 음악
    [SerializeField] private string returnMusic; // 이벤트 종료 후 복귀할 음악 

    private bool eventStarted = false;
    private BoxCollider2D triggerCollider;
    private EventBattle battle;

    private void Awake()
    {
        TryGetComponent(out triggerCollider);
        if (TryGetComponent(out EventBattle _eventBattle))
        {
            battle = _eventBattle;
        }
    }

    void Start()
    {
        if (DataBase.Instance.IsShopOpened(shopId))
        {
            // 이미 완료된 이벤트면 닫는다.
            gameObject.SetActive(false);
            return;
        }
        // 전투 전 대화 데이터 준비
        if (preBattleDialogGroupId > 0)
        {
            DialogUI.Instance.DialogDataGenerete(preBattleDialogGroupId, false, ReadyToBattle);
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody") && !eventStarted)
        {
            ReadyToStartEvent();
            triggerCollider.enabled = false;
        }
    }
    private void ReadyToStartEvent()
    {
        eventStarted = true;
        WorldTime.WorldTime.Instance.TimeStop();
        InputManager.Instance.SwitchActionMap("UI");
        SoundManager.Instance.TransitionBGM(eventMusic, 2f);
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(EventStartSequence());
    }
    private IEnumerator EventStartSequence()
    {
        // 플레이어 이동
        yield return new WaitForSeconds(dialogDelay);
        if (enochMovePos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(enochMovePos);
            yield return new WaitForSeconds(playerMoveTime);
        }

        // 대화 시작
        InGameUIManager.Instance.ToggleBox(false, true);
        yield return new WaitForSeconds(dialogDelay);

        if (preBattleDialogGroupId > 0)
        {
            DialogUI.Instance.ShowDialog();
        }
        else
        {
            ReadyToBattle();
        }
    }
    private void ReadyToBattle()
    {
        npc.StartWave();
        SoundManager.Instance.TransitionBGM(battleMusic, 2f);
        InputManager.Instance.SwitchActionMap("Player");
        WorldTime.WorldTime.Instance.StartWorldTime();
        battle.BattleStart();
    }

    public void BattleEnd()
    {
        SoundManager.Instance.TransitionBGM(eventMusic, 2f);
        InputManager.Instance.SwitchActionMap("UI");
        WorldTime.WorldTime.Instance.TimeStop();
        npc.EndWave();
        ReadyToEndEvent();
        StartCoroutine(EventEndSequence());
    }
    private void ReadyToEndEvent()
    {
        // 전투 후 대화 데이터 준비
        if (postBattleDialogGroupId > 0)
        {
            DialogUI.Instance.DialogDataGenerete(postBattleDialogGroupId, false, EventComplete);
        }
    }
    private IEnumerator EventEndSequence()
    {
        // 플레이어 이동
        yield return new WaitForSeconds(dialogDelay);
        if (enochMovePos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(enochMovePos);
            yield return new WaitForSeconds(playerMoveTime);
        }
        // 대화 시작
        InGameUIManager.Instance.ToggleBox(false, true);
        yield return new WaitForSeconds(dialogDelay);

        if (postBattleDialogGroupId > 0)
        {
            DialogUI.Instance.ShowDialog();
        }
        else
        {
            EventComplete();
        }
    }
    private void EventComplete()
    {
        OpenDoor();
        SoundManager.Instance.TransitionBGM(returnMusic, 3f);
        DataBase.Instance.SetShopOpened(shopId);
        StartCoroutine(NpcMove());
    }
    private IEnumerator NpcMove()
    {
        float dir = Mathf.Sign(npcOutPos.position.x - npc.transform.position.x);
        if (!Mathf.Approximately(dir, npc.transform.localScale.x))
        {
            npc.Rotation();
        }
        while (Vector2.Distance(npc.transform.position, npcOutPos.position) >= 0.1f)
        {
            npc.Move();
            yield return null;
        }
        if (useTutoPopup)
        {
            TutoPopup();
        }
        else
        {
            EventEnd();
        }
        npc.StopMove();
        gameObject.SetActive(false);
    }
    private void TutoPopup()
    {
        DataBase.Instance.PauseGame(true);
        string popupString = Parser.Instance.FindStringByEnum(tutoStringId);
        PopupUI.Instance
            .PopupType(PopupType.message)
            .SetMessage(popupString)
            .OnClose(EventEnd)
            .Show();
    }
    private void EventEnd()
    {
        DataBase.Instance.FullHeal();
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
        InputManager.Instance.SwitchActionMap("Player");
        WorldTime.WorldTime.Instance.StartWorldTime();
    }
    public void CloseDoor()
    {
        if (door != null)
        {
            door.MoveToTarget();
        }
    }
    private void OpenDoor()
    {
        if (door != null)
        {
            door.MoveToOriginal();
        }
    }
}

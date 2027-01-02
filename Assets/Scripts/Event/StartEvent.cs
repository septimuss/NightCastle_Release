using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using TMPro;

public class StartEvent : MonoBehaviour
{
    [SerializeField] private GameObject rebecca;
    [SerializeField] private CinemachineVirtualCamera currentCamera;
    [SerializeField] private EventBattle battle;
    [SerializeField] private Transform enochPos;
    [SerializeField] private Transform rebeccaPos;
    [SerializeField] private Transform outPos;

    [Header("EventSetting")]
    [SerializeField] private float rebeccaLookTime;
    [SerializeField] private float enochMoveTime;
    [SerializeField] private float talkDelay;
    [SerializeField] private float battleEndDelay;
    [SerializeField] private float moveWaiting;
    [SerializeField] private float enochEndMoveTime;
    [Header("Talk PreBattle")]
    [SerializeField] private int groupidA;
    [Header("Talk PostBattle")]
    [SerializeField] private int groupidB;

    private Collider2D enoch;
    private NpcController npcController;
    private bool introStarted = false;
    private Transform enochTr;
    private bool _inited;

    private void EnsureInitialized()
    {
        if (_inited) return;
        _inited = true;

        rebecca.TryGetComponent(out npcController);
        DialogUI.Instance.DialogDataGenerete(groupidA, false, ReadyToBattle);
        InGameUIManager.Instance.tutorialCanvas.alpha = 0f;
        InGameUIManager.Instance.SetTutorialTextByKey("TXT_TUTO_BASIC");
    }

    private void Start()
    {
        EnsureInitialized();
    }

    // NEW: 트리거 의존 없이 인트로 시작
    public void Begin(Transform playerRoot)
    {
        if (introStarted) return;
        introStarted = true;

        EnsureInitialized();

        enochTr = playerRoot;

        // PlayerBody 콜라이더가 프리팹 최상단(루트)
        enoch = playerRoot.GetComponent<Collider2D>();

        StartCoroutine(BoyMeetsGirl());
    }

    private IEnumerator BoyMeetsGirl()
    {
        currentCamera.gameObject.SetActive(true);
        int prevPriority = currentCamera.Priority;
        currentCamera.Priority = 10_000; // 다른 VCam보다 확실히 높게
        InGameUIManager.Instance.ToggleBox(true, false, 0f, 2f);
        yield return new WaitForSecondsRealtime(rebeccaLookTime);
        if (currentCamera != null)
        {
            currentCamera.Follow = rebecca.transform;
        }
        yield return new WaitForSecondsRealtime(rebeccaLookTime);
        if (currentCamera != null)
        {
            currentCamera.Follow = enochTr;
        }
        DataBase.Instance.PlayerMoveDuration(1f, enochMoveTime);
        yield return new WaitForSecondsRealtime(enochMoveTime);
        npcController.Rotation();
        InGameUIManager.Instance.ToggleBox(false, false, 0f, 2f);
        yield return new WaitForSeconds(talkDelay);
        DialogUI.Instance.ShowDialog();
    }
    private void ReadyToBattle()
    {
        InputManager.Instance.SwitchActionMap("IntroPlayer");
        SoundManager.Instance.PlaySound2D("startmap", 0f, true, SoundType.BGM);
        if (npcController != null)
        {
            npcController.BeginCombat();
        }
        InGameUIManager.Instance.RefreshTutorialText();
        StartCoroutine(CoFadeIn(2f));
        battle.BattleStart();
    }
    public void BattleEnd()
    {
        if (npcController != null)
        {
            npcController.StopCombatAndCancelCasting();
        }
        InputManager.Instance.SwitchActionMap("UI");
        DialogUI.Instance.DialogDataGenerete(groupidB, false, EndEvent);
        StartCoroutine(CoFadeOut(2f));
        StartCoroutine(BattleEndSquence());
    }
    private IEnumerator BattleEndSquence()
    {
        yield return new WaitForSeconds(battleEndDelay);
        DataBase.Instance.PlayerMoveToPosition(enochPos);
        if (npcController != null)
        {
            npcController.AbortCombatAndMoveTo(rebeccaPos, -1f);
        }
        yield return new WaitForSeconds(moveWaiting);
        if (npcController != null)
        {
            float extraWait = 0f;
            while (npcController.IsMovingToPosition && extraWait < 3f)
            {
                extraWait += Time.deltaTime;
                yield return null;
            }
            npcController.SetFacing(-1f);
        }
        if (enoch != null)
        {
            enoch.transform.localScale = new Vector3(1f, 1f, 1f);
        }
        yield return new WaitForSeconds(1f);
        DialogUI.Instance.ShowDialog();
    }

    IEnumerator CoFadeIn(float fadeInTime)
    {
        float process = 0f;
        // Fade In
        while (process < 1.0f)
        {
            process += Time.unscaledDeltaTime / fadeInTime;
            InGameUIManager.Instance.tutorialCanvas.alpha = Mathf.Lerp(0.0f, 1.0f, process);  // Fade from 0 to 1
            yield return null;
        }
    }

    IEnumerator CoFadeOut(float fadeOutTime)
    {
        float process = 0f;
        // Fade In
        while (process < 1.0f)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            InGameUIManager.Instance.tutorialCanvas.alpha = Mathf.Lerp(1.0f, 0.0f, process);  // Fade from 1 to 0
            yield return null;
        }
    }
    void SetFollow(Transform t, string label)
    {
        if (currentCamera == null) { Debug.LogWarning("[VCam] missing"); return; }
        if (t == null) { Debug.LogWarning($"[VCam] target null: {label}"); return; }

        currentCamera.gameObject.SetActive(true);
        currentCamera.Follow = t;
        // 필요하면 LookAt도 동일하게:
        // currentCamera.LookAt = t;

        var brain = Camera.main ? Camera.main.GetComponent<Cinemachine.CinemachineBrain>() : null;
        var live = brain ? brain.ActiveVirtualCamera : null;

        Debug.Log($"[VCam] Follow ← {label} ({t.name}), " +
                  $"live={live?.VirtualCameraGameObject?.name}, " +
                  $"prio={currentCamera.Priority}");
    }
    private void EndEvent()
    {
        if (npcController != null)
        {
            npcController.AbortCombatAndMoveTo(outPos);
        }
        DataBase.Instance.PlayerMoveDuration(1f, enochEndMoveTime);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine;
using UI.Popups;
using Cinemachine;
using UnityEngine.Rendering.Universal;

public class WaveManager : MonoBehaviour
{
    [SerializeField] private bool transmissionOpenWave = true;
    [SerializeField] private InteractionManager interaction;
    [SerializeField] private CinemachineVirtualCamera currentCamera;
    [SerializeField] private SecondChapelEvent eventData;
    [SerializeField] private GameObject rebecca;
    [SerializeField] private Transform enochPos;
    [SerializeField] private GameObject sceneMove;
    [SerializeField] private Transform fxPurification;
    [SerializeField] private Transform whiteOut;
    [SerializeField] private Light2D[] glassLights;
    [SerializeField] private GameObject[] toggleObjects;
    [Header("웨이브 세팅")]
    [SerializeField] private WaveSummonManager wave;
    [SerializeField] public float waveEndTime;
    [SerializeField] private float growthRate = 0.5f;


    [HideInInspector] public bool waveStart;

    private bool notIntro;
    private string popupString;
    private float timer;
    public float CurrentWaveTimer => timer;
    private string chapelName = "Chapel";
    private Animator animator;

    private void Start()
    {
        if (rebecca.transform.GetChild(0).TryGetComponent(out Animator _animator))
        {
            animator = _animator;
        }
        if(TryGetComponent(out interaction))
        {
            notIntro = true;
        }
    }

    private void OnEnable()
    {
        if (interaction != null)
        {
            interaction.OnInteractionTriggered += HandleInteraction;
        }
    }

    private void OnDisable()
    {
        if (rebecca && SanctuaryZone.Rebecca == rebecca.transform)
        {
            SanctuaryZone.Rebecca = null;
            if (BibleRuntime.Current) BibleRuntime.Current.Clear();
        }
        if (interaction != null)
        {
            interaction.OnInteractionTriggered -= HandleInteraction;
        }
    }

    private void HandleInteraction()
    {
        interaction.triggercollider.enabled = false;
        DataBase.Instance.PauseGame(true);
        PopupActive();
    }

    private void Update()
    {
        // 웨이브가 시작하면 종료 시간을 카운팅
        if (waveStart)
        {
            timer += Time.deltaTime;
            for (int i = 0; i < glassLights.Length; i++)
            {
                glassLights[i].intensity = Mathf.Lerp(0f, 1f, timer / waveEndTime);
            }

            if (timer >= waveEndTime)
            {
                timer = 0f;
                waveStart = false;
                WaveEnd();
            }
        }
    }

    public void WaveStarted()
    {
        if (toggleObjects.Length != 0)
        {
            foreach (var wall in toggleObjects)
            {
                bool active = wall.gameObject.activeSelf;
                wall.gameObject.SetActive(!active);
            }
        }
        wave.WaveSummonStart();
        rebecca.SetActive(true);
        SanctuaryZone.Rebecca = rebecca.transform;
        if(sceneMove != null)
        {
            sceneMove.SetActive(false);
        }
        waveStart = true;
        InGameUIManager.Instance.waveUI.Bind(this, snapToStart: true, show: true);
    }
    public void WaveEnd()
    {
        SanctuaryZone.Rebecca = null;
        if (BibleRuntime.Current) BibleRuntime.Current.Clear();
        foreach (var wall in toggleObjects)
        {
            bool active = wall.gameObject.activeSelf;
            wall.gameObject.SetActive(!active);
        }
        if (InGameUIManager.Instance.bossUI.gameObject.activeInHierarchy)
        {
            InGameUIManager.Instance.bossUI.ToggleHpBar(false);
        }
        InGameUIManager.Instance.waveUI.Unbind(hide: true);
        if (!DataBase.Instance.transmissionActive && transmissionOpenWave)
        {
            DataBase.Instance.transmissionActive = true;
        }
        MarkWaveInteractionCompleted();
        MarkWaveCleared();
        StartCoroutine(WaveEndNotice());
    }

    private IEnumerator WaveEndNotice()
    {
        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("UI");
        InGameUIManager.Instance.ToggleBox(true, false);
        currentCamera.Follow = rebecca.transform;
        yield return new WaitForSecondsRealtime(1f);
        animator.SetBool("special", true);
        yield return new WaitForSecondsRealtime(1f);
        fxPurification.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(0.5f);
        whiteOut.gameObject.SetActive(true);
        float currentScale = 1f;
        while (currentScale < 20f)
        {
            currentScale *= Mathf.Exp(growthRate * Time.unscaledDeltaTime);
            whiteOut.localScale = new Vector2(currentScale, whiteOut.localScale.y);
            yield return null;
        }
        LoadChapel();
    }
    private void MarkWaveCleared()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        string sceneName = scene.name;
        DataBase.Instance.SetWaveCleared(sceneName, true);
    }
    private void MarkWaveInteractionCompleted()
    {
        if (interaction == null) return;
        int iid = interaction.id;
        if (iid != 0)
        {
            DataBase.Instance.MarkInteractionAsCompleted(iid);
        }
    }
    private void LoadChapel()
    {
        // 현재 샤펠 씬 네임을 해당 웨이브 씬으로 변경.
        Scene scene = SceneManager.GetActiveScene();
        DataBase.Instance.chapelSceneName = scene.name;
        if (scene.name == "EmptyChapel1001")
        {
            DataBase.Instance.PlayerReset();
            // 웨이브 종료 시 샤펠로 보낸다
            WorldTime.WorldTime.Instance.initWorldTIme();
            WorldTime.WorldTime.Instance.StartWorldTime();
            WorldTime.WorldTime.Instance.NextMorning();
            DaynightManager.Instance.DaynightSetting();
            LoadingSceneController.Instance.LoadScene(chapelName, () =>
            {
                DataBase.Instance.CreatePlayerCharacter(Parser.Instance.loadPos);
                var intro = FindAnyObjectByType<FirstChapelVisit>();
                intro.EventStart();
            });
        }
        else
        {
            WorldTime.WorldTime.Instance.StartWorldTime();
            LoadingSceneController.Instance.LoadGameplayScene(chapelName, () =>
            {
                DataBase.Instance.CreatePlayerCharacter(Parser.Instance.loadPos);
                InGameUIManager.Instance.ToggleBox(false, true);
                DataBase.Instance.PauseGame(false);
                InputManager.Instance.SwitchActionMap("Player");
            });
        }
    }

    public void PopupActive()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_PURIFICATION_QUESTION");
        PopupUI.Instance.PopupType(PopupType.select).SetMessage(popupString).OnYes(OnSelectYes).OnNo(OnSelectNo).Show();
    }
    void OnSelectYes()
    {
        if (WorldTime.WorldTime.Instance.currentTime.timeZone == WorldTime.ETimeZone.midnight)
        {
            popupString = Parser.Instance.FindStringByEnum("TXT_PURIFICATION_FAIL");
            PopupUI.Instance.PopupType(PopupType.message).SetMessage(popupString).OnClose(OnDialogClose).Show();
        }
        else
        {
            interaction.triggercollider.enabled = false;
            PopupUI.Instance.ResetPopup();
            if(eventData != null)
            {
                InputManager.Instance.SwitchActionMap("UI");
                LoadingSceneController.Instance.gameObject.SetActive(true);
                LoadingSceneController.Instance.FadeIn(2f, eventData.StartEvent);
            }
            else
            {
                OnDialogClose();
            }
        }
    }
    void OnSelectNo()
    {
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
        interaction.triggercollider.enabled = false;
    }
    void OnDialogClose()
    {
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
    }
}

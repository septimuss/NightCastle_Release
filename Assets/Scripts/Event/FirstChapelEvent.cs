using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FirstChapelEvent : MonoBehaviour
{
    [SerializeField] private GameObject rebecca;
    [SerializeField] private Transform rebeccaPos;
    [SerializeField] private Transform enochPos;
    [SerializeField] private WaveManager wave;

    [Header("EventSetting")]
    [SerializeField] private float enochMoveTime;
    [SerializeField] private float talkDelay;
    [Header("Talk PreBattle")]
    [SerializeField] private int groupidA;

    private NpcController npcController;
    private Collider2D eventCollider;
    private bool eventStarted;

    private void Awake()
    {
        TryGetComponent(out eventCollider);
    }

    private void Start()
    {
        if (DataBase.Instance.IsWaveCleared("EmptyChapel1001"))
        {
            rebecca.gameObject.SetActive(false);
            eventCollider.enabled = false;
            return;
        }
        else
        {
            if (rebecca.TryGetComponent(out NpcController _npcController))
            {
                npcController = _npcController;
            }
            SoundManager.Instance.FadeCurrentBGMOut(1.5f); // 1.5초에 걸쳐 0으로
            DialogUI.Instance.DialogDataGenerete(groupidA, false, StartPurification);
            npcController.NPCMoveToPosition(rebeccaPos);
            InputManager.Instance.SwitchActionMap("IntroPlayer");
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            if (!eventStarted)
            {
                eventStarted = true;
                InputManager.Instance.SwitchActionMap("UI");
                StartCoroutine(ReadyForPurification());
            }
            else
            {
                return;
            }
        }
    }
    private IEnumerator ReadyForPurification()
    {
        DataBase.Instance.PlayerMoveToPosition(enochPos);
        yield return new WaitForSeconds(enochMoveTime);
        npcController.Rotation();
        yield return new WaitForSeconds(talkDelay);
        DialogUI.Instance.ShowDialog();
    }
    private void StartPurification()
    {
        rebecca.SetActive(false);
        wave.WaveStarted();
        SoundManager.Instance.TransitionBGM("startmap", 1f);
        InputManager.Instance.SwitchActionMap("IntroPlayer");
        gameObject.SetActive(false);
    }
}

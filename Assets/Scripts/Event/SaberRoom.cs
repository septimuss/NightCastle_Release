using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaberRoom : MonoBehaviour
{
    [SerializeField] private Transform enochPos;
    [SerializeField] private GameObject saberTalk;
    [SerializeField] private GameObject saber;

    [Header("EventSetting")]
    [SerializeField] private float enochMoveTime;
    [SerializeField] private float talkDelay;
    [Header("Talk PreBattle")]
    [SerializeField] private int groupidA;

    private void Awake()
    {
        DialogUI.Instance.DialogDataGenerete(groupidA, false, StartBattle);
    }
    private void Start()
    {
        InGameUIManager.Instance.gameObject.SetActive(true);
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            StartEvent();
            InputManager.Instance.SwitchActionMap("UI");
            TryGetComponent(out BoxCollider2D box);
            box.enabled = false;
        }
    }
    public void StartEvent()
    {
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(CoStartEvent());
    }
    private IEnumerator CoStartEvent()
    {
        yield return new WaitForSeconds(talkDelay);
        DataBase.Instance.PlayerMoveToPosition(enochPos);
        yield return new WaitForSeconds(enochMoveTime);
        saberTalk.SetActive(true);
        InGameUIManager.Instance.ToggleBox(false, true);
        yield return new WaitForSeconds(talkDelay);
        DialogUI.Instance.ShowDialog();
    }
    private void StartBattle()
    {
        InputManager.Instance.SwitchActionMap("Player");
        saberTalk.SetActive(false);
        saber.SetActive(true);
    }
}

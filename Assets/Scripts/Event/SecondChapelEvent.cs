using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SecondChapelEvent : MonoBehaviour
{
    [SerializeField] private GameObject rebecca;
    [SerializeField] private Transform rebeccaPos;
    [SerializeField] private Transform enochPos;
    [SerializeField] private WaveManager wave;

    [Header("Talk PreBattle")]
    [SerializeField] private int groupidA;

    private void Start()
    {
        DialogUI.Instance.DialogDataGenerete(groupidA, false, StartPurification);
        InputManager.Instance.SwitchActionMap("UI");
    }

    public void StartEvent()
    {
        DataBase.Instance.PauseGame(true);
        WorldTime.WorldTime.Instance.TimeStop();
        rebecca.SetActive(true);
        DataBase.Instance.playerController.transform.position = enochPos.position;
        DataBase.Instance.playerController.transform.localScale = new Vector2(1f, 1f);
        LoadingSceneController.Instance.FadeOut(2f, DialogUI.Instance.ShowDialog);
    }

    private void StartPurification()
    {
        rebecca.SetActive(false);
        wave.WaveStarted();
        InputManager.Instance.SwitchActionMap("Player");
        gameObject.SetActive(false);
        DataBase.Instance.PauseGame(false);
    }
}

using System;
using UnityEngine;

public class WaveController : MonoBehaviour
{
    public InteractionManager interaction;
    [SerializeField] private WaveSummon wave;
    [SerializeField] private ObjectMover objectMover;
    [Header("Handle Object")]
    [SerializeField] private GameObject handleObject;
    [SerializeField] private bool atWaveStart;
    [SerializeField] private bool atWaveEnd;
    private void Start()
    {
        foreach (var item in DataBase.Instance.interactions)
        {
            if (item.id == interaction.id)
            {
                if (handleObject != null)
                {
                    handleObject.SetActive(!handleObject.activeSelf);
                }
            }
        }
    }
    private void OnEnable()
    {
        if (interaction != null)
        {
            interaction.OnInteractionTriggered += HandleInteraction;
        }
        if( wave != null)
        {
            WaveSummon.OnAllWavesCompleted += HandleWaveEnd;
        }
    }

    private void OnDisable()
    {
        if (interaction != null)
        {
            interaction.OnInteractionTriggered -= HandleInteraction;
        }
        if (wave != null)
        {
            WaveSummon.OnAllWavesCompleted -= HandleWaveEnd;
        }
    }
    private void HandleInteraction()
    {
        interaction.triggercollider.enabled = false;
        wave.StartWave();
        if (objectMover != null)
        {
            objectMover.MoveToOriginal();
        }
        if (handleObject != null)
        {
            handleObject.SetActive(atWaveStart);
        }
    }
    private void HandleWaveEnd(int roomId)
    {
        // RoomManager가 있다면 현재 방과 비교 (없으면 일단 수신 roomId 허용)
        if (RoomManager.Instance != null)
        {
            if (roomId != RoomManager.Instance.currentRoom)
                return;
        }
        if (objectMover != null)
        {
            objectMover.MoveToTarget();
        }
        if (handleObject != null)
        {
            handleObject.SetActive(atWaveEnd);
        }
    }
}

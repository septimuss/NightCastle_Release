using System;
using System.Collections;
using UnityEngine;

public class WorldTimeWatcher : MonoBehaviour
{
    [SerializeField] private int roomId;
    [SerializeField] private int enableHour;
    [SerializeField] private int disableHour;
    private GameObject[] obj;

    private int currentHour;

    void Start()
    {
        // 자식 오브젝트의 개수만큼 배열 크기를 설정
        obj = new GameObject[transform.childCount];

        // 모든 자식 오브젝트들을 배열에 저장
        for (int i = 0; i < transform.childCount; i++)
        {
            obj[i] = transform.GetChild(i).gameObject;
        }
        RoomManager.Instance.RoomChanged += CheckRoomChange;
    }
    private void OnDestroy()
    {
        if(RoomManager.Instance != null)
        {
            RoomManager.Instance.RoomChanged -= CheckRoomChange;
        }
        if (WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged -= CheckWorldTime;
        }
    }
    private bool TimeRange()
    {
        currentHour = WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours;
        if (enableHour < disableHour)
        {
            // 시작 시간이 끝 시간보다 작은 경우 (예시 8시 ~ 22시)
            return currentHour >= enableHour && currentHour < disableHour;
        }
        else
        {
            // 시작 시간이 끝 시간보다 큰 경우 (예시 20시 ~ 6시)
            return currentHour >= enableHour || currentHour < disableHour;
        }
    }

    private void CheckRoomChange(object sender, RoomManager.RoomArgs e)
    {
        // 방에 들어왔을때만 처리한다
        if (RoomManager.Instance.currentRoom == roomId)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged += CheckWorldTime;
            bool result = TimeRange();
            if (result)
            {
                foreach (GameObject _obj in obj)
                {
                    if (_obj != null)
                    {
                        _obj.SetActive(true);
                    }
                }
            }
        }
        // 현재 방이 아니면 다 꺼버림
        else
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged -= CheckWorldTime;
            foreach (GameObject _obj in obj)
            {
                if (_obj != null)
                {
                    _obj.SetActive(false);
                }
            }
        }
    }
    private void CheckWorldTime(object sender, TimeSpan newTime)
    {
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == enableHour)
        {
            foreach (GameObject _obj in obj)
            {
                if (_obj != null)
                {
                    _obj.SetActive(true);
                }
            }
        }
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == disableHour)
        {
            foreach (GameObject _obj in obj)
            {
                if (_obj != null)
                {
                    _obj.SetActive(false);
                }
            }
        }
    }
}

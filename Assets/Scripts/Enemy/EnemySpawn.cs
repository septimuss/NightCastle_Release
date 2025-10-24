using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WorldTime;

public class EnemySpawn : MonoBehaviour
{
    [Header("스폰 그룹 설정")]
    public ETimeZone timeZone; // 그룹 전체에 적용될 타임존
    public List<Spawn> spawnList = new List<Spawn>();
    private CameraBoundaryManager room;

    private void Awake()
    {
        if (room == null)
        {
            room = GetComponentInParent<CameraBoundaryManager>();
        }
        if (spawnList != null)
        {
            foreach (Spawn obj in spawnList)
            {
                obj.roomid = room.roomId;
                obj.SyncPrefabName();
            }
        }
    }
    private void OnValidate()
    {
        // 인스펙터에서 GameObject 설정 시 자동으로 name 저장
        foreach (var spawn in spawnList)
        {
            spawn.SyncPrefabName();
        }
    }
}

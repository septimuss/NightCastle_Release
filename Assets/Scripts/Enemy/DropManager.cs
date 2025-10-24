using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DropManager : MonoBehaviour
{
    private StatsManager stats;
    private List<DropInfo> getId = new List<DropInfo>();
    private DropInfo targetDrop;
    private void Awake()
    {
        if (TryGetComponent(out StatsManager _stats))
        {
            stats = _stats;
        }
    }
    public void Start()
    {
        getId = Parser.Instance.drops.FindAll(x => x.id == stats.charaterId);
        targetDrop = getId.Find(x => x.level == stats.currentLevel);
    }

    public void DropSoul(Vector2 _pos)
    {
        DataBase.Instance.CreateSoul(_pos, targetDrop.dropMin, targetDrop.dropMax);
    }
}

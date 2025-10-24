using System.Collections.Generic;
using UnityEngine;

public class ItemRespawnManager : MonoBehaviour
{
    private readonly List<(int id, GameObject go)> bodyitems = new();
    private GameObject[] items;

    private void Awake()
    {
        bodyitems.Clear();
        // 하위 모든 바디 아이템 수집
        var ids = GetComponentsInChildren<BodyItemId>(includeInactive: true);
        foreach (var it in ids)
        {
            bodyitems.Add((it.id, it.gameObject));
        }

        // DB 상태로 가시성 적용
        foreach (var (id, go) in bodyitems)
        {
            bool canSpawn = DataBase.Instance.IsBodyItemAvailable(id);
            go.SetActive(canSpawn);
        }
        items = new GameObject[transform.childCount];

        for (int i = 0; i < transform.childCount; i++)
        {
            items[i] = transform.GetChild(i).gameObject;
            items[i].TryGetComponent(out ItemInfo itemInfo);
            if (DataBase.Instance.inventoryItems.TryGetValue(itemInfo.itemId, out Item _item))
            {
                items[i].SetActive(false);
            }
        }
    }

    // 바디 아이템에서 호출 (트리거/인터랙션 후)
    public void OnPicked(int id)
    {
        DataBase.Instance.MarkBodyItemPicked(id);

        // 해당 오브젝트만 끄기
        for (int i = 0; i < bodyitems.Count; i++)
        {
            if (bodyitems[i].id == id && bodyitems[i].go != null)
            {
                bodyitems[i].go.SetActive(false);
                break;
            }
        }
    }
}
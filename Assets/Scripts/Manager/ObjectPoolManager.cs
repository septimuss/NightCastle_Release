using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ObjectPoolManager : MonoBehaviour
{
    [System.Serializable]
    private class ObjectInfo
    {
        public GameObject perfab; // typo지만 기존 유지
        public int count;
    }

    public static ObjectPoolManager instance;
    public bool IsReady { get; private set; }

    [SerializeField] private ObjectInfo[] objectInfos = null;

    // 생성 파라미터(이번 스폰에만 사용됨)
    private string objectName;
    private Vector2 objectPos;
    private Quaternion objectRot; // 추가

    private readonly Dictionary<string, IObjectPool<GameObject>> objectPoolDic = new();
    private readonly Dictionary<string, GameObject> goDic = new();

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Init();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
        objectPoolDic.Clear();
        goDic.Clear();
        IsReady = false;
    }

    private void Init()
    {
        IsReady = false;

        for (int idx = 0; idx < objectInfos.Length; idx++)
        {
            var info = objectInfos[idx];
            var pool = new ObjectPool<GameObject>(CreatePooledItem, OnTakeFromPool, OnReturnedToPool,
                                                  OnDestroyPoolObject, true, info.count, info.count);

            if (goDic.ContainsKey(info.perfab.name))
            {
                Debug.LogFormat("{0} 이미 등록된 오브젝트입니다.", info.perfab.name);
                continue;
            }

            goDic.Add(info.perfab.name, info.perfab);
            objectPoolDic.Add(info.perfab.name, pool);

            // 프리워밍: 프리팹의 기본 회전으로 미리 생성
            objectName = info.perfab.name;
            objectPos = Vector2.zero;
            objectRot = info.perfab.transform.rotation;

            for (int i = 0; i < info.count; i++)
            {
                var poolAbleGo = CreatePooledItem().GetComponent<PoolAble>();
                poolAbleGo.Pool.Release(poolAbleGo.gameObject);
            }
        }

        Debug.Log("오브젝트풀링 준비 완료");
        IsReady = true;
    }

    // 생성(풀에 실제로 새 인스턴스를 만들 때 1회 호출)
    private GameObject CreatePooledItem()
    {
        GameObject src = goDic[objectName];

        // 회전 반영
        GameObject poolGo = Instantiate(src, objectPos, objectRot);

        poolGo.GetComponent<PoolAble>().Pool = objectPoolDic[objectName];
        return poolGo;
    }

    // 대여
    private void OnTakeFromPool(GameObject poolGo)
    {
        if (poolGo == null) return;

        // 위치/회전 동시 세팅
        poolGo.transform.SetPositionAndRotation(objectPos, objectRot);
        poolGo.SetActive(true);
    }

    // 반환
    private void OnReturnedToPool(GameObject poolGo)
    {
        if (poolGo == null) return;

        // (선택) 프리팹 기본 회전으로 되돌리기 — 다음 사용 시 예측 가능
        string key = poolGo.name.Replace("(Clone)", "").Trim();
        if (goDic.TryGetValue(key, out var prefab) && prefab != null)
        {
            poolGo.transform.rotation = prefab.transform.rotation;
        }

        poolGo.SetActive(false);
    }

    // 삭제
    private void OnDestroyPoolObject(GameObject poolGo)
    {
        if (poolGo != null)
        {
            Destroy(poolGo);
        }
    }

    public bool HasPool(string _name)
    {
        return !string.IsNullOrEmpty(_name) && objectPoolDic.ContainsKey(_name);
    }

    // 위치만 지정
    public GameObject GetGo(string goName, Vector2 pos)
    {
        return GetGo(goName, pos, null);
    }

    // 위치+회전 지정(원하면 회전까지 전달)
    public GameObject GetGo(string goName, Vector2 pos, Quaternion? rot)
    {
        if (this == null || !goDic.ContainsKey(goName))
        {
            Debug.LogFormat("{0} 이 이름이 오브젝트 풀에 없습니다.", goName);
            return null;
        }

        objectName = goName;
        objectPos = pos;
        objectRot = rot ?? goDic[goName].transform.rotation; // 기본은 프리팹 회전

        var pool = objectPoolDic[goName];
        GameObject result = pool.Get();

        // 씬 언로드 등으로 이미 파괴된 풀 엔트리가 섞여 있으면 폐기하고 유효한 인스턴스 확보
        int guard = 0;
        while (result == null && guard < 128)
        {
            guard++;
            result = pool.Get();
        }

        if (result == null)
        {
            result = CreatePooledItem();
            OnTakeFromPool(result);
        }

        return result;
    }
}

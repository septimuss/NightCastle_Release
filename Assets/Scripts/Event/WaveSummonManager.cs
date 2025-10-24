using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.XR;

public class WaveSummonManager : MonoBehaviour
{
    [Serializable]
    public struct WaveData
    {
        public float startTimer;
        public float endTimer;
        public float summonTimer;
        public string enemyName;
        public Transform[] summonPosition;
    }

    [SerializeField] public List<WaveData> waveDatas;
    public WaveManager manager;
    private float timer;


    public void WaveSummonStart()
    {
        timer = 0f;
        for (int i = 0; i < waveDatas.Count; i++)
        {
            StartCoroutine(CoWaveCheck(waveDatas[i]));
        }
    }
    private void Update()
    {
        if (manager != null && manager.waveStart)
        {
            timer += Time.deltaTime;
        }
    }
    private IEnumerator CoWaveCheck(WaveData data)
    {
        float summonCount = 0;
        while(data.endTimer >= timer)
        {
            if(data.startTimer <= timer)
            {
                summonCount += Time.deltaTime;
                if (data.summonTimer <= summonCount)
                {
                    for (int i = 0; i < data.summonPosition.Length; i++)
                    {
                        var enemy = ObjectPoolManager.instance.GetGo(data.enemyName, data.summonPosition[i].position);
                        enemy.TryGetComponent(out EnemyController controller);
                        controller.originTransform = data.summonPosition[i];
                        if (data.summonPosition[i].localPosition.x > 0)
                        {
                            enemy.transform.localScale = new Vector3(-1f, 1f, 1f);
                        }
                    }
                    summonCount = 0;
                }
            }
            yield return null;
        }
    }

}

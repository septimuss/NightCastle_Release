using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

public class LampController : MonoBehaviour
{
    [SerializeField] private bool autoStart = false;
    [SerializeField] private int enableHour;
    [SerializeField] private int disableHour;
    [SerializeField] private Light2D target;
    [SerializeField] private float blinkDelayMax;
    [SerializeField] private float blinkDelayMin;
    [SerializeField] private float intensityMax;
    [SerializeField] private float intensityMin;
    [SerializeField] private float blickSpeed = 0.1f;
    private int currentHour;
    private Coroutine coroutine;
    private bool stopBlick;

    void Start()
    {
        if (DataBase.Instance.activateLamp || autoStart)
        {
            stopBlick = false;
            LampStart();
        }

    }

    public void LampStart()
    {
        bool result = TimeRange();
        if (result)
        {
            StartBlink();
        }
        WorldTime.WorldTime.Instance.WorldTimeHourChanged += CheckWorldTime;
    }

    private void OnDestroy()
    {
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
    private void CheckWorldTime(object sender, TimeSpan newTime)
    {
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == enableHour)
        {
            StartBlink();
        }
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == disableHour)
        {
            StopBlink();
        }
    }
    public void StartBlink()
    {
        target.gameObject.SetActive(true);
        coroutine = StartCoroutine(BlickFadeIn());
    }
    public void StopBlink()
    {
        stopBlick = true;
        if(coroutine != null)
        {
            StopCoroutine(coroutine);
        }
        coroutine = StartCoroutine(BlickFadeOut());
    }

    private IEnumerator BlickRandom()
    {
        float _blinkDelay = Random.Range(blinkDelayMin, blinkDelayMax);
        float _intensity = Random.Range(intensityMin, intensityMax);
        if (_intensity > target.intensity)
        {
            while (target.intensity < _intensity)
            {
                target.intensity = target.intensity + Time.deltaTime;
                yield return null;
            }
        }
        else if (_intensity < target.intensity)
        {
            while (target.intensity > _intensity)
            {
                target.intensity = target.intensity - Time.deltaTime;
                yield return null;
            }
        }
        yield return new WaitForSeconds(_blinkDelay);
        if (coroutine != null && !stopBlick)
        {
            StopCoroutine(coroutine);
            coroutine = StartCoroutine(BlickRandom());
        }
    }
    private IEnumerator BlickFadeOut()
    {
        if (0.01f < target.intensity)
        {
            while (target.intensity > 0.01f)
            {
                target.intensity = target.intensity - Time.deltaTime * blickSpeed;
                yield return null;
            }
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
            }
            target.gameObject.SetActive(false);
        }
    }

    private IEnumerator BlickFadeIn()
    {
        if (intensityMax > target.intensity)
        {
            while (target.intensity < intensityMax)
            {
                target.intensity = target.intensity + Time.deltaTime * blickSpeed;
                yield return null;
            }
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
            }
            coroutine = StartCoroutine(BlickRandom());
        }
    }
}

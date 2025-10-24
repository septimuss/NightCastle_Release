using System.Collections;
using UnityEngine.Rendering.Universal;
using UnityEngine;

public class LightBlink : MonoBehaviour
{
    [SerializeField] private Light2D target;
    [SerializeField] private float blinkDelayMax;
    [SerializeField] private float blinkDelayMin;
    [SerializeField] private float intensityMax;
    [SerializeField] private float intensityMin;
    [SerializeField] private float blickSpeed = 0.1f;

    private Coroutine coroutine;
    private void OnEnable()
    {
        StartBlink();
    }

    public void StartBlink()
    {
        StartCoroutine(BlickFadeIn());
    }

    public void StopBlink()
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            StartCoroutine(BlickFadeOut());
        }
    }

    private IEnumerator BlickRandom()
    {
        float _blinkDelay = Random.Range(blinkDelayMin, blinkDelayMax);
        float _intensity = Random.Range(intensityMin, intensityMax);
        //Debug.Log(_intensity);
        if (_intensity > target.intensity)
        {
            while (target.intensity < _intensity)
            {
                target.intensity = target.intensity + Time.deltaTime;
                yield return null;
            }
        }
        if (_intensity < target.intensity)
        {
            while (target.intensity > _intensity)
            {
                target.intensity = target.intensity - Time.deltaTime;
                yield return null;
            }
        }
        yield return new WaitForSeconds(_blinkDelay);
        coroutine = StartCoroutine(BlickRandom());
    }
    private IEnumerator BlickFadeOut()
    {
        if (0f < target.intensity)
        {
            while (target.intensity > 0f)
            {
                target.intensity = target.intensity - Time.deltaTime * blickSpeed;
                yield return null;
            }
            gameObject.SetActive(false);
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
            coroutine = StartCoroutine(BlickRandom());
        }
    }
}

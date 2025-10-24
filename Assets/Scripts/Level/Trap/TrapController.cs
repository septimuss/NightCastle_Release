using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

public class TrapController : MonoBehaviour
{
    [SerializeField] private float trapDamageRatio = 0.1f; // 트랩 데미지는 최대 체력 비율
    [SerializeField] private float damageCheckDelay = 0.6f;
    [SerializeField] private float addforceX;
    [SerializeField] private float addforceY;

    [Header("fire trap")]
    [SerializeField] private Light2D target;
    [SerializeField] private float blinkDelayMax;
    [SerializeField] private float blinkDelayMin;
    [SerializeField] private float intensityMax;
    [SerializeField] private float intensityMin;
    [SerializeField] private float blickSpeed = 0.1f;
    private float timer;
    private bool stopBlick;
    private Coroutine coroutine;

    private void Start()
    {
        timer = damageCheckDelay;
        if (target != null)
        {
            StartBlink();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            if (collision.TryGetComponent(out StatsManager stats))
            {
                timer = damageCheckDelay;
                int damage = Mathf.RoundToInt(stats.stats.maxHp * trapDamageRatio);
                Vector2 knockbackDir = new Vector2(-1f, 0f);
                stats.TryEnterDamageGate(damage, knockbackDir, addforceX, addforceY, false);
            }
        }
    }
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            timer -= Time.deltaTime;
            if (collision.TryGetComponent(out StatsManager stats) && timer <= 0)
            {
                timer = damageCheckDelay;
                int damage = Mathf.RoundToInt(stats.stats.maxHp * trapDamageRatio);
                Vector2 knockbackDir = new Vector2(-1f, 0f);
                stats.TryEnterDamageGate(damage, knockbackDir, addforceX, addforceY, false);
            }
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
        if (coroutine != null)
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

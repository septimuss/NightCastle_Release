using System.Collections;
using System.Net;
using UnityEngine;

public class FXController : PoolAble
{
    [SerializeField] public float lifeTime; // 0이면 무한대 (여기서 릴리즈하지 않음)

    private float timer;
    private bool lifeTimeCheck = false;
    private TrailRenderer trailRenderer;

    private void OnEnable()
    {
        timer = 0f;
        if (global::NightCastle.CommonVFX.NCCommonBurst.Begin(this))
        {
            lifeTimeCheck = false;
            return;
        }
        if (lifeTime <= 0f)
        {
            lifeTimeCheck = false;
        }
        else
        {
            lifeTimeCheck = true;
        }
        if (TryGetComponent(out trailRenderer))
        {
            trailRenderer.enabled = true;
        }
    }
    private void OnDisable()
    {
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.enabled = false;
        }
    }
    private void OnDestroy()
    {
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
        }
    }
    private void Update()
    {
        if (lifeTimeCheck)
        {
            timer += Time.deltaTime;
            if (timer > lifeTime)
            {
                timer = 0f;
                lifeTimeCheck = false;
                ReleaseObject();
            }
        }
    }
    public void ForceReleaseFX()
    {
        lifeTimeCheck = false;
        ReleaseObject();
    }
}
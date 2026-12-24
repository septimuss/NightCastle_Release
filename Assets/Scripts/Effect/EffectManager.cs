using System;
using System.Collections.Generic;
using UnityEngine;

public enum EffectType
{
    Heal,
    Barrier,
    RiskBoost,
    Shield,
    Float,
    Revive,
}


public class StatusEffect
{
    public EffectType effectType;
    public float duration;
    public float tickInterval; // 새로운 속성
    public Action onStart;
    public Action onTick;
    public Action onEnd;

    private float remainingTime;
    private float tickTimer;

    public StatusEffect(
        EffectType type,
        float duration,
        float tickInterval,
        Action onStart,
        Action onTick,
        Action onEnd)
    {
        this.effectType = type;
        this.duration = duration;
        this.tickInterval = tickInterval;
        this.onStart = onStart;
        this.onTick = onTick;
        this.onEnd = onEnd;

        this.remainingTime = duration;
        this.tickTimer = 0f;
    }

    public bool Update(float deltaTime)
    {
        remainingTime -= deltaTime;
        tickTimer += deltaTime;

        if (tickInterval > 0f && tickTimer >= tickInterval)
        {
            tickTimer -= tickInterval; // 누적된 시간 처리
            onTick?.Invoke();
        }

        if (remainingTime <= 0f)
        {
            onEnd?.Invoke();
            return true; // 종료됨
        }

        return false;
    }
}


public class EffectManager : MonoBehaviour
{
    private List<StatusEffect> activeEffects = new List<StatusEffect>();

    public int ActiveEffectCount => activeEffects.Count;

    public void AddEffect(StatusEffect effect)
    {
        effect.onStart?.Invoke();
        activeEffects.Add(effect);
        if (InGameUIManager.HasInstance && InGameUIManager.Instance != null && effect.effectType == EffectType.Heal)
        {
            InGameUIManager.Instance.ShowRegeneIcon(true);
        }
        if (InGameUIManager.HasInstance && InGameUIManager.Instance != null && effect.effectType == EffectType.RiskBoost)
        {
            InGameUIManager.Instance.ShowExileIcon(true);
        }
    }

    public bool HasEffect(EffectType type)
    {
        return activeEffects.Exists(e => e.effectType == type);
    }

    public bool TryGetEffect(EffectType type, out StatusEffect effect)
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            if (activeEffects[i].effectType == type)
            {
                effect = activeEffects[i];
                return true;
            }
        }

        effect = null;
        return false;
    }

    public void RemoveEffect(EffectType type)
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            if (activeEffects[i].effectType == type)
            {
                activeEffects[i].onEnd?.Invoke();
                activeEffects.RemoveAt(i);
            }
        }
    }

    public void AdvanceEffects(float deltaTime)
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            if (activeEffects[i].Update(deltaTime))
            {
                activeEffects.RemoveAt(i);
            }
        }
    }

    void Update()
    {
        AdvanceEffects(Time.deltaTime);
    }
}

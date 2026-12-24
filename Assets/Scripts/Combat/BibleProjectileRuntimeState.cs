using System;
using System.Collections.Generic;

/// <summary>
/// 바이블 시전으로 생성된 개별 투사체 인스턴스에 복사되는 런타임 상태.
/// 생성 직후 첫 충돌 전에 확정값을 복사하며, 풀 반환 및 재대여 시 완전히 초기화한다.
/// </summary>
public sealed class BibleProjectileRuntimeState
{
    private readonly Dictionary<BibleAbilityEffectKey, float> activeValues =
        new Dictionary<BibleAbilityEffectKey, float>();
    private readonly HashSet<int> hitTargetIds = new HashSet<int>();

    public bool IsConfigured { get; private set; }
    public int MagicId { get; private set; }
    public int BibleLevel { get; private set; }
    public EMagicType MagicType { get; private set; }
    public int BasePower { get; private set; }
    public float PowerScale { get; set; } = 1f;
    public int ActionCounter { get; set; }
    public int ActiveEffectCount => activeValues.Count;
    public IReadOnlyCollection<int> HitTargetIds => hitTargetIds;

    public event Action<ProjectileController> OnReleasedOrExpired;

    public void CopyFrom(BibleCastContext context, int basePower)
    {
        Reset();
        if (context == null)
        {
            return;
        }

        IsConfigured = true;
        MagicId = context.MagicId;
        BibleLevel = context.Level;
        MagicType = context.MagicType;
        BasePower = basePower;
        PowerScale = 1f;
        ActionCounter = 0;

        IReadOnlyList<BibleAbilityDefinition> abilities = context.ActiveAbilities;
        for (int i = 0; i < abilities.Count; i++)
        {
            BibleAbilityDefinition ability = abilities[i];
            if (ability != null && ability.EffectKey != BibleAbilityEffectKey.None)
            {
                activeValues[ability.EffectKey] = ability.Value;
            }
        }
    }

    public bool TryGetValue(BibleAbilityEffectKey effectKey, out float value)
    {
        if (effectKey != BibleAbilityEffectKey.None && activeValues.TryGetValue(effectKey, out value))
        {
            return true;
        }

        value = 0f;
        return false;
    }

    public bool HasEffect(BibleAbilityEffectKey effectKey)
    {
        return effectKey != BibleAbilityEffectKey.None && activeValues.ContainsKey(effectKey);
    }

    public bool TryRegisterHitTarget(int targetInstanceId)
    {
        return hitTargetIds.Add(targetInstanceId);
    }

    public bool HasHitTarget(int targetInstanceId)
    {
        return hitTargetIds.Contains(targetInstanceId);
    }

    public bool HasReleaseListeners => OnReleasedOrExpired != null;

    public void InvokeReleasedOrExpired(ProjectileController projectile)
    {
        Action<ProjectileController> handler = OnReleasedOrExpired;
        OnReleasedOrExpired = null;
        handler?.Invoke(projectile);
    }

    public void Reset()
    {
        IsConfigured = false;
        MagicId = 0;
        BibleLevel = 0;
        MagicType = EMagicType.none;
        BasePower = 0;
        PowerScale = 1f;
        ActionCounter = 0;
        activeValues.Clear();
        hitTargetIds.Clear();
        OnReleasedOrExpired = null;
    }
}

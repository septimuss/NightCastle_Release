using System;
using System.Collections.Generic;
using UnityEngine;

public enum BibleAbilityMilestoneState
{
    Locked = 0,
    Active = 1,
    Superseded = 2,
}

public sealed class BibleAbilityMilestone
{
    public BibleAbilityDefinition Definition { get; }
    public BibleAbilityMilestoneState State { get; }

    public int MagicId => Definition.MagicId;
    public int UnlockLevel => Definition.UnlockLevel;
    public BibleAbilityEffectKey EffectKey => Definition.EffectKey;
    public float Value => Definition.Value;
    public string DescriptionKey => Definition.DescriptionKey;

    public bool IsLocked => State == BibleAbilityMilestoneState.Locked;
    public bool IsActive => State == BibleAbilityMilestoneState.Active;
    public bool IsSuperseded => State == BibleAbilityMilestoneState.Superseded;

    public BibleAbilityMilestone(BibleAbilityDefinition definition, BibleAbilityMilestoneState state)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        State = state;
    }
}

public sealed class BibleAbilityResolution
{
    private readonly Dictionary<BibleAbilityEffectKey, BibleAbilityDefinition> activeByKey;
    private readonly BibleAbilityDefinition[] activeList;

    public int MagicId { get; }
    public int Level { get; }
    public int ActiveCount => activeList.Length;
    public IReadOnlyList<BibleAbilityDefinition> ActiveAbilities => activeList;
    public int? NextUnlockLevel { get; }
    public BibleAbilityDefinition NextUnlockAbility { get; }

    public BibleAbilityResolution(
        int magicId,
        int level,
        IReadOnlyList<BibleAbilityDefinition> activeAbilities,
        int? nextUnlockLevel,
        BibleAbilityDefinition nextUnlockAbility)
    {
        MagicId = magicId;
        Level = BibleAbilityResolver.ClampLevel(level);
        NextUnlockLevel = nextUnlockLevel;
        NextUnlockAbility = nextUnlockAbility;

        if (activeAbilities == null || activeAbilities.Count == 0)
        {
            activeList = Array.Empty<BibleAbilityDefinition>();
            activeByKey = new Dictionary<BibleAbilityEffectKey, BibleAbilityDefinition>(0);
            return;
        }

        var copy = new List<BibleAbilityDefinition>(activeAbilities.Count);
        activeByKey = new Dictionary<BibleAbilityEffectKey, BibleAbilityDefinition>(activeAbilities.Count);

        for (int i = 0; i < activeAbilities.Count; i++)
        {
            BibleAbilityDefinition def = activeAbilities[i];
            if (def == null || def.EffectKey == BibleAbilityEffectKey.None)
            {
                continue;
            }

            if (activeByKey.ContainsKey(def.EffectKey))
            {
                // 같은 EffectKey가 중복 전달되더라도 상위 항목 하나만 유지한다.
                activeByKey[def.EffectKey] = def;
                for (int j = 0; j < copy.Count; j++)
                {
                    if (copy[j].EffectKey == def.EffectKey)
                    {
                        copy[j] = def;
                        break;
                    }
                }
            }
            else
            {
                activeByKey.Add(def.EffectKey, def);
                copy.Add(def);
            }
        }

        activeList = copy.Count > 0 ? copy.ToArray() : Array.Empty<BibleAbilityDefinition>();
    }

    public bool TryGetValue(BibleAbilityEffectKey effectKey, out float value)
    {
        if (effectKey != BibleAbilityEffectKey.None &&
            activeByKey.TryGetValue(effectKey, out BibleAbilityDefinition def))
        {
            value = def.Value;
            return true;
        }

        value = 0f;
        return false;
    }

    public bool TryGetAbility(BibleAbilityEffectKey effectKey, out BibleAbilityDefinition definition)
    {
        if (effectKey != BibleAbilityEffectKey.None &&
            activeByKey.TryGetValue(effectKey, out definition))
        {
            return true;
        }

        definition = null;
        return false;
    }

    public bool HasEffect(BibleAbilityEffectKey effectKey)
    {
        return effectKey != BibleAbilityEffectKey.None && activeByKey.ContainsKey(effectKey);
    }
}

/// <summary>
/// 시전 시점에 확정되는 읽기 전용 바이블 시전 컨텍스트.
/// 공유 Magic 인스턴스를 수정하지 않도록 기본 필드를 값으로 복사해 보관한다.
/// </summary>
public sealed class BibleCastContext
{
    public int MagicId { get; }
    public int Level { get; }
    public string MagicName { get; }
    public EMagicType MagicType { get; }
    public int Cost { get; }
    public float DamageRatio { get; }
    public float AtkRatio { get; }
    public float DefRatio { get; }
    public int HpRecovery { get; }
    public int SpRecovery { get; }
    public float Duration { get; }
    public float Tick { get; }

    public BibleAbilityResolution Resolution { get; }
    public IReadOnlyList<BibleAbilityDefinition> ActiveAbilities => Resolution.ActiveAbilities;
    public int ActiveAbilityCount => Resolution.ActiveCount;

    public BibleCastContext(Magic magic, int level, BibleAbilityResolution resolution)
    {
        if (magic == null)
        {
            throw new ArgumentNullException(nameof(magic));
        }

        if (resolution == null)
        {
            throw new ArgumentNullException(nameof(resolution));
        }

        MagicId = magic.magicId;
        Level = BibleAbilityResolver.ClampLevel(level);
        MagicName = magic.magicName ?? string.Empty;
        MagicType = magic.magicType;
        Cost = magic.cost;
        DamageRatio = magic.damageRatio;
        AtkRatio = magic.atkRatio;
        DefRatio = magic.defRatio;
        HpRecovery = magic.hpRecovery;
        SpRecovery = magic.spRecovery;
        Duration = magic.duration;
        Tick = magic.tick;
        Resolution = resolution;
    }

    public bool TryGetValue(BibleAbilityEffectKey effectKey, out float value)
    {
        return Resolution.TryGetValue(effectKey, out value);
    }

    public bool TryGetAbility(BibleAbilityEffectKey effectKey, out BibleAbilityDefinition definition)
    {
        return Resolution.TryGetAbility(effectKey, out definition);
    }

    public bool HasEffect(BibleAbilityEffectKey effectKey)
    {
        return Resolution.HasEffect(effectKey);
    }
}

/// <summary>
/// 바이블 시전 시 레벨·기본 마법·추가 능력 사전을 조회하는 공급자 인터페이스.
/// 기본 런타임에서는 DataBase와 Parser를 조회하고, 테스트에서는 전용 공급자를 주입할 수 있다.
/// </summary>
public interface IBibleCastDataProvider
{
    int GetBibleLevel(int magicId);
    bool TryGetMagic(int magicId, int level, out Magic magic);
    IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> GetBibleAbilities();
}

/// <summary>
/// 바이블 Lv.5 / Lv.10 추가 능력 해금 판정 및 UI 마일스톤 계산기.
/// 전투와 UI가 동일한 해금 규칙을 공유하도록 순수 함수 중심으로 구성한다.
/// </summary>
public static class BibleAbilityResolver
{
    public const int MinBibleLevel = 1;
    public const int MaxBibleLevel = 10;

    public static int ClampLevel(int level)
    {
        if (level < MinBibleLevel)
        {
            return MinBibleLevel;
        }

        if (level > MaxBibleLevel)
        {
            return MaxBibleLevel;
        }

        return level;
    }

    public static BibleAbilityResolution Resolve(int magicId, int level)
    {
        return Resolve(magicId, level, GetDefaultAbilities());
    }

    public static BibleAbilityResolution Resolve(
        int magicId,
        int level,
        IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities)
    {
        LookupPair(magicId, abilities, out BibleAbilityDefinition lv5, out BibleAbilityDefinition lv10);
        return Resolve(magicId, level, lv5, lv10);
    }

    public static BibleAbilityResolution Resolve(
        int magicId,
        int level,
        BibleAbilityDefinition lv5Ability,
        BibleAbilityDefinition lv10Ability)
    {
        int clampedLevel = ClampLevel(level);
        BibleAbilityDefinition lv5 = NormalizeStage(magicId, BibleAbilityLoader.UnlockLevelFirst, lv5Ability);
        BibleAbilityDefinition lv10 = NormalizeStage(magicId, BibleAbilityLoader.UnlockLevelSecond, lv10Ability);

        List<BibleAbilityDefinition> active = null;

        if (clampedLevel >= BibleAbilityLoader.UnlockLevelSecond)
        {
            if (lv5 != null && lv10 != null)
            {
                if (lv5.EffectKey == lv10.EffectKey)
                {
                    // 같은 EffectKey는 상위 단계(Lv.10) 값으로 대체한다. (합산·중복 실행 금지)
                    active = new List<BibleAbilityDefinition>(1) { lv10 };
                }
                else
                {
                    // 서로 다른 EffectKey는 동시 적용한다.
                    active = new List<BibleAbilityDefinition>(2) { lv5, lv10 };
                }
            }
            else if (lv5 != null)
            {
                active = new List<BibleAbilityDefinition>(1) { lv5 };
            }
            else if (lv10 != null)
            {
                active = new List<BibleAbilityDefinition>(1) { lv10 };
            }
        }
        else if (clampedLevel >= BibleAbilityLoader.UnlockLevelFirst)
        {
            if (lv5 != null)
            {
                active = new List<BibleAbilityDefinition>(1) { lv5 };
            }
        }

        int? nextUnlockLevel = null;
        BibleAbilityDefinition nextUnlockAbility = null;

        if (lv5 != null && clampedLevel < BibleAbilityLoader.UnlockLevelFirst)
        {
            nextUnlockLevel = BibleAbilityLoader.UnlockLevelFirst;
            nextUnlockAbility = lv5;
        }
        else if (lv10 != null && clampedLevel < BibleAbilityLoader.UnlockLevelSecond)
        {
            nextUnlockLevel = BibleAbilityLoader.UnlockLevelSecond;
            nextUnlockAbility = lv10;
        }

        return new BibleAbilityResolution(magicId, clampedLevel, active, nextUnlockLevel, nextUnlockAbility);
    }

    public static IReadOnlyList<BibleAbilityMilestone> GetMilestones(int magicId, int level)
    {
        return GetMilestones(magicId, level, GetDefaultAbilities());
    }

    public static IReadOnlyList<BibleAbilityMilestone> GetMilestones(
        int magicId,
        int level,
        IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities)
    {
        LookupPair(magicId, abilities, out BibleAbilityDefinition lv5, out BibleAbilityDefinition lv10);
        return GetMilestones(magicId, level, lv5, lv10);
    }

    public static IReadOnlyList<BibleAbilityMilestone> GetMilestones(
        int magicId,
        int level,
        BibleAbilityDefinition lv5Ability,
        BibleAbilityDefinition lv10Ability)
    {
        int clampedLevel = ClampLevel(level);
        BibleAbilityDefinition lv5 = NormalizeStage(magicId, BibleAbilityLoader.UnlockLevelFirst, lv5Ability);
        BibleAbilityDefinition lv10 = NormalizeStage(magicId, BibleAbilityLoader.UnlockLevelSecond, lv10Ability);

        if (lv5 == null && lv10 == null)
        {
            return Array.Empty<BibleAbilityMilestone>();
        }

        var milestones = new List<BibleAbilityMilestone>(2);

        if (lv5 != null)
        {
            BibleAbilityMilestoneState lv5State;
            if (clampedLevel < BibleAbilityLoader.UnlockLevelFirst)
            {
                lv5State = BibleAbilityMilestoneState.Locked;
            }
            else if (clampedLevel >= BibleAbilityLoader.UnlockLevelSecond &&
                     lv10 != null &&
                     lv10.EffectKey == lv5.EffectKey)
            {
                lv5State = BibleAbilityMilestoneState.Superseded;
            }
            else
            {
                lv5State = BibleAbilityMilestoneState.Active;
            }

            milestones.Add(new BibleAbilityMilestone(lv5, lv5State));
        }

        if (lv10 != null)
        {
            BibleAbilityMilestoneState lv10State = clampedLevel >= BibleAbilityLoader.UnlockLevelSecond
                ? BibleAbilityMilestoneState.Active
                : BibleAbilityMilestoneState.Locked;

            milestones.Add(new BibleAbilityMilestone(lv10, lv10State));
        }

        return milestones;
    }

    public static bool TryBuildBibleCastContext(
        int magicId,
        IBibleCastDataProvider dataProvider,
        out BibleCastContext context)
    {
        context = null;
        if (magicId <= 0 || dataProvider == null)
        {
            return false;
        }

        int clampedLevel = ClampLevel(dataProvider.GetBibleLevel(magicId));
        if (!dataProvider.TryGetMagic(magicId, clampedLevel, out Magic magic) || magic == null)
        {
            return false;
        }

        IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities =
            dataProvider.GetBibleAbilities();
        BibleAbilityResolution resolution = Resolve(magicId, clampedLevel, abilities);
        context = new BibleCastContext(magic, clampedLevel, resolution);
        return true;
    }

    private static void LookupPair(
        int magicId,
        IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities,
        out BibleAbilityDefinition lv5,
        out BibleAbilityDefinition lv10)
    {
        lv5 = null;
        lv10 = null;

        if (magicId <= 0 || abilities == null || abilities.Count == 0)
        {
            return;
        }

        abilities.TryGetValue((magicId, BibleAbilityLoader.UnlockLevelFirst), out lv5);
        abilities.TryGetValue((magicId, BibleAbilityLoader.UnlockLevelSecond), out lv10);
    }

    private static BibleAbilityDefinition NormalizeStage(
        int magicId,
        int expectedUnlockLevel,
        BibleAbilityDefinition candidate)
    {
        if (candidate == null || candidate.EffectKey == BibleAbilityEffectKey.None)
        {
            return null;
        }

        if (candidate.UnlockLevel != expectedUnlockLevel)
        {
            return null;
        }

        if (magicId > 0 && candidate.MagicId != magicId)
        {
            return null;
        }

        return candidate;
    }

    private static IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> GetDefaultAbilities()
    {
        if (!Application.isPlaying)
        {
            Parser existing = UnityEngine.Object.FindFirstObjectByType<Parser>();
            return existing != null ? existing.bibleAbilitiesDict : null;
        }

        Parser parser = Parser.Instance;
        return parser != null ? parser.bibleAbilitiesDict : null;
    }
}

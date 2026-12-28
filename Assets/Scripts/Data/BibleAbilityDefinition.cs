using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// 등록된 바이블 추가 능력 효과 키.
/// 기존 직렬화 값 보존을 위해 신규 키는 항상 마지막에 추가한다.
/// </summary>
public enum BibleAbilityEffectKey
{
    None = 0,
    RayCleanse = 1,
    RayWidthScale = 2,
    InstantHealRatio = 3,
    PierceBonus = 4,
    PierceCap = 5,
    OrbitCleanseCount = 6,
    OrbitLaunch = 7,
    ReflectBonus = 8,
    ReflectCap = 9,
    RiskDurationBonus = 10,
    RiskDefLossCap = 11,
    HolyPathMastery = 12,
    OrbStageCap = 13,
    OrbitBlock = 14,
    OrbitSpeedScale = 15,
    RiskMpRatio = 16,
    SanctuaryRadiusScale = 17,
    SpiritHoming = 18,
    SpiritExtraShot = 19,
    JudgmentFieldSeconds = 20,
}

public enum BibleAbilityValueUnit
{
    Switch,
    Ratio,
    Multiplier,
    Count,
    Seconds,
}

public enum BibleAbilityDiagnosticSeverity
{
    Warning,
    Error,
}

public enum BibleAbilityDiagnosticCode
{
    MissingFile,
    InvalidHeader,
    InvalidColumnCount,
    InvalidMagicId,
    UnknownMagicId,
    NotBibleItem,
    InvalidUnlockLevel,
    MissingMagicLevel,
    InvalidEffectKey,
    IncompatibleMagicType,
    InvalidValue,
    NonIntegerValue,
    ValueOutOfRange,
    DuplicateKey,
    MissingDescriptionKey,
    DuplicateDescriptionKey,
    MissingLocalizedDescription,
    UnregisteredHandler,
    MissingReleaseAbilityRow,
}

public sealed class BibleAbilityEffectRule
{
    private readonly EMagicType[] allowedMagicTypes;

    public BibleAbilityEffectKey EffectKey { get; }
    public string KeyName { get; }
    public IReadOnlyList<EMagicType> AllowedMagicTypes => allowedMagicTypes;
    public BibleAbilityValueUnit Unit { get; }
    public float MinValue { get; }
    public float MaxValue { get; }
    public bool RequiresInteger { get; }

    public BibleAbilityEffectRule(
        BibleAbilityEffectKey effectKey,
        BibleAbilityValueUnit unit,
        float minValue,
        float maxValue,
        bool requiresInteger,
        params EMagicType[] allowedMagicTypes)
    {
        if (effectKey == BibleAbilityEffectKey.None)
        {
            throw new ArgumentException("EffectKey cannot be None.", nameof(effectKey));
        }

        if (allowedMagicTypes == null || allowedMagicTypes.Length == 0)
        {
            throw new ArgumentException("At least one allowed EMagicType is required.", nameof(allowedMagicTypes));
        }

        if (float.IsNaN(minValue) || float.IsInfinity(minValue) ||
            float.IsNaN(maxValue) || float.IsInfinity(maxValue) ||
            minValue > maxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(minValue), "MinValue and MaxValue must be finite and MinValue <= MaxValue.");
        }

        EffectKey = effectKey;
        KeyName = effectKey.ToString();
        Unit = unit;
        MinValue = minValue;
        MaxValue = maxValue;
        RequiresInteger = requiresInteger;

        this.allowedMagicTypes = new EMagicType[allowedMagicTypes.Length];
        Array.Copy(allowedMagicTypes, this.allowedMagicTypes, allowedMagicTypes.Length);
    }

    public bool IsAllowedFor(EMagicType magicType)
    {
        for (int i = 0; i < allowedMagicTypes.Length; i++)
        {
            if (allowedMagicTypes[i] == magicType)
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>
/// 능력별 허용 바이블 타입·단위·최솟값·최댓값을 한 곳에 정의하는 규칙 카탈로그.
/// 별도 타입이 필요한 신규 바이블(03~05)은 해당 SPEC에서 규칙을 추가한다.
/// </summary>
public sealed class BibleAbilityRuleCatalog
{
    public static readonly BibleAbilityRuleCatalog Default = CreateDefault();

    private readonly Dictionary<string, BibleAbilityEffectRule> rulesByName;
    private readonly Dictionary<BibleAbilityEffectKey, BibleAbilityEffectRule> rulesByKey;

    public IReadOnlyCollection<BibleAbilityEffectRule> Rules => rulesByKey.Values;

    public BibleAbilityRuleCatalog(IEnumerable<BibleAbilityEffectRule> rules)
    {
        rulesByName = new Dictionary<string, BibleAbilityEffectRule>(StringComparer.Ordinal);
        rulesByKey = new Dictionary<BibleAbilityEffectKey, BibleAbilityEffectRule>();

        if (rules == null)
        {
            return;
        }

        foreach (BibleAbilityEffectRule rule in rules)
        {
            if (rule == null)
            {
                continue;
            }

            if (rulesByKey.ContainsKey(rule.EffectKey))
            {
                throw new InvalidOperationException($"Duplicate BibleAbilityEffectRule for key '{rule.EffectKey}'.");
            }

            rulesByKey.Add(rule.EffectKey, rule);
            rulesByName.Add(rule.KeyName, rule);
        }
    }

    public bool TryGetRule(string effectKeyName, out BibleAbilityEffectRule rule)
    {
        if (string.IsNullOrEmpty(effectKeyName))
        {
            rule = null;
            return false;
        }

        return rulesByName.TryGetValue(effectKeyName, out rule);
    }

    public bool TryGetRule(BibleAbilityEffectKey effectKey, out BibleAbilityEffectRule rule)
    {
        return rulesByKey.TryGetValue(effectKey, out rule);
    }

    private static BibleAbilityRuleCatalog CreateDefault()
    {
        return new BibleAbilityRuleCatalog(new[]
        {
            // 25: 신성한 광선 (holyray)
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.RayCleanse,
                BibleAbilityValueUnit.Switch,
                1f, 1f, requiresInteger: true,
                EMagicType.holyray),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.RayWidthScale,
                BibleAbilityValueUnit.Multiplier,
                0.1f, 5.0f, requiresInteger: false,
                EMagicType.holyray),

            // 26: 치유의 기도 (heal)
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.InstantHealRatio,
                BibleAbilityValueUnit.Ratio,
                0.01f, 1.0f, requiresInteger: false,
                EMagicType.heal),

            // 27: 검은 은총 (megido)
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.OrbStageCap,
                BibleAbilityValueUnit.Count,
                2f, 3f, requiresInteger: true,
                EMagicType.megido),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.PierceBonus,
                BibleAbilityValueUnit.Ratio,
                0.01f, 5.0f, requiresInteger: false,
                EMagicType.megido),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.PierceCap,
                BibleAbilityValueUnit.Count,
                1f, 20f, requiresInteger: true,
                EMagicType.megido),

            // 28: 사천사의 성환 (barrier)
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.OrbitBlock,
                BibleAbilityValueUnit.Count,
                1f, 1f, requiresInteger: true,
                EMagicType.barrier),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.OrbitSpeedScale,
                BibleAbilityValueUnit.Multiplier,
                1f, 5f, requiresInteger: false,
                EMagicType.barrier),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.OrbitCleanseCount,
                BibleAbilityValueUnit.Count,
                1f, 10f, requiresInteger: true,
                EMagicType.barrier),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.OrbitLaunch,
                BibleAbilityValueUnit.Switch,
                1f, 1f, requiresInteger: true,
                EMagicType.barrier),

            // 29: 성광의 길. Keep the old enum values for compatibility.
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.HolyPathMastery,
                BibleAbilityValueUnit.Count,
                2f, 3f, requiresInteger: true,
                EMagicType.bounce),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.ReflectBonus,
                BibleAbilityValueUnit.Ratio,
                0.01f, 5.0f, requiresInteger: false,
                EMagicType.bounce),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.ReflectCap,
                BibleAbilityValueUnit.Count,
                1f, 20f, requiresInteger: true,
                EMagicType.bounce),

            // 30: 희생 (enhance)
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.RiskMpRatio,
                BibleAbilityValueUnit.Ratio,
                0.01f, 1f, requiresInteger: false,
                EMagicType.enhance),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.RiskDurationBonus,
                BibleAbilityValueUnit.Seconds,
                0.1f, 60.0f, requiresInteger: false,
                EMagicType.enhance),
            new BibleAbilityEffectRule(
                BibleAbilityEffectKey.RiskDefLossCap,
                BibleAbilityValueUnit.Ratio,
                0.0f, 1.0f, requiresInteger: false,
                EMagicType.enhance),
            new BibleAbilityEffectRule(BibleAbilityEffectKey.SanctuaryRadiusScale, BibleAbilityValueUnit.Multiplier,
                1f, 1.5f, requiresInteger: false, EMagicType.shield),
            new BibleAbilityEffectRule(BibleAbilityEffectKey.SpiritHoming, BibleAbilityValueUnit.Switch,
                1f, 1f, requiresInteger: true, EMagicType.spirit),
            new BibleAbilityEffectRule(BibleAbilityEffectKey.SpiritExtraShot, BibleAbilityValueUnit.Count,
                1f, 1f, requiresInteger: true, EMagicType.spirit),
            new BibleAbilityEffectRule(BibleAbilityEffectKey.JudgmentFieldSeconds, BibleAbilityValueUnit.Seconds,
                0.5f, 30f, requiresInteger: false, EMagicType.judgment),
        });
    }
}

/// <summary>
/// 실제 배포 빌드에 구현된 C# 바이블 추가 능력 처리기 목록.
/// 테스트용 처리기는 배포 빌드에 포함하지 않는다.
/// </summary>
public static class BibleAbilityHandlerRegistry
{
    private static readonly HashSet<BibleAbilityEffectKey> registeredHandlers = new HashSet<BibleAbilityEffectKey>
    {
        BibleAbilityEffectKey.HolyPathMastery,
        BibleAbilityEffectKey.RayWidthScale,
        BibleAbilityEffectKey.InstantHealRatio,
        BibleAbilityEffectKey.OrbStageCap,
        BibleAbilityEffectKey.OrbitBlock,
        BibleAbilityEffectKey.OrbitSpeedScale,
        BibleAbilityEffectKey.RiskMpRatio,
        BibleAbilityEffectKey.SanctuaryRadiusScale,
        BibleAbilityEffectKey.SpiritHoming,
        BibleAbilityEffectKey.SpiritExtraShot,
        BibleAbilityEffectKey.JudgmentFieldSeconds,
    };

    public static IReadOnlyCollection<BibleAbilityEffectKey> RegisteredHandlers => registeredHandlers;

    public static bool IsRegistered(BibleAbilityEffectKey effectKey)
    {
        return effectKey != BibleAbilityEffectKey.None && registeredHandlers.Contains(effectKey);
    }
}

[Serializable]
public sealed class BibleAbilityDefinition
{
    public int MagicId { get; }
    public int UnlockLevel { get; }
    public BibleAbilityEffectKey EffectKey { get; }
    public float Value { get; }
    public string DescriptionKey { get; }
    public int SourceLineNumber { get; }

    public BibleAbilityDefinition(
        int magicId,
        int unlockLevel,
        BibleAbilityEffectKey effectKey,
        float value,
        string descriptionKey,
        int sourceLineNumber = 0)
    {
        MagicId = magicId;
        UnlockLevel = unlockLevel;
        EffectKey = effectKey;
        Value = value;
        DescriptionKey = descriptionKey ?? string.Empty;
        SourceLineNumber = sourceLineNumber;
    }
}

public sealed class BibleAbilityDiagnostic
{
    public BibleAbilityDiagnosticSeverity Severity { get; }
    public BibleAbilityDiagnosticCode Code { get; }
    public string FileName { get; }
    public int LineNumber { get; }
    public int MagicId { get; }
    public int UnlockLevel { get; }
    public string Reason { get; }

    public BibleAbilityDiagnostic(
        BibleAbilityDiagnosticSeverity severity,
        BibleAbilityDiagnosticCode code,
        string fileName,
        int lineNumber,
        int magicId,
        int unlockLevel,
        string reason)
    {
        Severity = severity;
        Code = code;
        FileName = fileName ?? string.Empty;
        LineNumber = lineNumber;
        MagicId = magicId;
        UnlockLevel = unlockLevel;
        Reason = reason ?? string.Empty;
    }

    public string FormatMessage()
    {
        string lineLabel = LineNumber > 0
            ? "L" + LineNumber.ToString(CultureInfo.InvariantCulture)
            : "-";
        string idLabel = MagicId > 0
            ? MagicId.ToString(CultureInfo.InvariantCulture)
            : "-";
        string levelLabel = UnlockLevel > 0
            ? UnlockLevel.ToString(CultureInfo.InvariantCulture)
            : "-";

        return $"[BibleAbility][{Code}] file='{FileName}', line={lineLabel}, MagicId={idLabel}, UnlockLevel={levelLabel}: {Reason}";
    }
}

public sealed class BibleAbilityLoadResult
{
    public IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> Abilities { get; }
    public IReadOnlyList<BibleAbilityDiagnostic> Diagnostics { get; }
    public bool HasFileOrHeaderError { get; }

    public bool HasErrors
    {
        get
        {
            for (int i = 0; i < Diagnostics.Count; i++)
            {
                if (Diagnostics[i].Severity == BibleAbilityDiagnosticSeverity.Error)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public bool HasWarnings
    {
        get
        {
            for (int i = 0; i < Diagnostics.Count; i++)
            {
                if (Diagnostics[i].Severity == BibleAbilityDiagnosticSeverity.Warning)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public BibleAbilityLoadResult(
        Dictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities,
        List<BibleAbilityDiagnostic> diagnostics,
        bool hasFileOrHeaderError)
    {
        Abilities = abilities ?? new Dictionary<(int magicId, int unlockLevel), BibleAbilityDefinition>();
        Diagnostics = diagnostics ?? new List<BibleAbilityDiagnostic>();
        HasFileOrHeaderError = hasFileOrHeaderError;
    }
}

using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 바이블 Lv.5 / Lv.10 추가 능력 설명 문자열을 공용 규칙으로 로컬라이징·포맷한다.
/// </summary>
public static class BibleAbilityFormatter
{
    public static string FormatValue(BibleAbilityEffectKey effectKey, float value)
    {
        if (BibleAbilityRuleCatalog.Default.TryGetRule(effectKey, out BibleAbilityEffectRule rule))
        {
            switch (rule.Unit)
            {
                case BibleAbilityValueUnit.Multiplier:
                {
                    if (effectKey == BibleAbilityEffectKey.OrbitSpeedScale)
                        return value.ToString("0.##", CultureInfo.InvariantCulture);
                    float deltaPercent = (value - 1f) * 100f;
                    string sign = deltaPercent > 0f ? "+" : string.Empty;
                    return sign + deltaPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
                }

                case BibleAbilityValueUnit.Ratio:
                {
                    float percent = value * 100f;
                    return percent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
                }

                case BibleAbilityValueUnit.Count:
                    return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);

                case BibleAbilityValueUnit.Seconds:
                    return value.ToString("0.#", CultureInfo.InvariantCulture) + "s";

                case BibleAbilityValueUnit.Switch:
                default:
                    return value.ToString("0.#", CultureInfo.InvariantCulture);
            }
        }

        return value.ToString("0.#", CultureInfo.InvariantCulture);
    }

    public static string FormatDescription(BibleAbilityDefinition definition)
    {
        if (definition == null)
        {
            return string.Empty;
        }

        string template = ResolveLocalizedTemplate(definition.DescriptionKey);
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        if (!template.Contains("{0}"))
        {
            return template;
        }

        string formattedValue = FormatValue(definition.EffectKey, definition.Value);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, formattedValue);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    public static string FormatMilestoneLine(BibleAbilityMilestone milestone)
    {
        if (milestone == null || milestone.Definition == null)
        {
            return string.Empty;
        }

        string desc = FormatDescription(milestone.Definition);
        string line = $"LV{milestone.UnlockLevel} : {desc}";

        if (milestone.IsSuperseded)
        {
            string supersededLabel = MenuDetailPanel.GetLocalized("LABEL_ABILITY_SUPERSEDED", "Upgraded");
            line = $"{line} [{supersededLabel}]";
        }

        return line;
    }

    public static string FormatUnlockPreviewLine(BibleAbilityDefinition definition)
    {
        if (definition == null)
        {
            return string.Empty;
        }

        string desc = FormatDescription(definition);
        string template = MenuDetailPanel.GetLocalized(
            "TXT_LAB_ABILITY_UNLOCK_PREVIEW",
            "Lv.{0} Ability Unlock: {1}");

        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, definition.UnlockLevel, desc);
        }
        catch (FormatException)
        {
            return $"Lv.{definition.UnlockLevel} : {desc}";
        }
    }

    private static string ResolveLocalizedTemplate(string descriptionKey)
    {
        if (string.IsNullOrWhiteSpace(descriptionKey))
        {
            return string.Empty;
        }

        if (Parser.Instance == null)
        {
            return descriptionKey;
        }

        if (Enum.TryParse(descriptionKey, false, out EStringType parsed) &&
            Enum.IsDefined(typeof(EStringType), parsed))
        {
            string resolved = Parser.Instance.FindStringByEnum(parsed);
            if (!string.IsNullOrWhiteSpace(resolved) &&
                !string.Equals(resolved, descriptionKey, StringComparison.Ordinal))
            {
                return resolved;
            }
        }

        string byName = Parser.Instance.FindStringByEnum(descriptionKey);
        return !string.IsNullOrWhiteSpace(byName) ? byName : descriptionKey;
    }
}

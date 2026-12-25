using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class BibleAbilityTextFormatter
{
#if UNITY_EDITOR
    public static System.Collections.Generic.IReadOnlyDictionary<(int, int), BibleAbilityDefinition> PreviewRows;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPreview() => PreviewRows = null;
#endif

    private static System.Collections.Generic.IReadOnlyList<BibleAbilityMilestone> Milestones(int id, int level)
    {
#if UNITY_EDITOR
        if (PreviewRows != null)
            return BibleAbilityResolver.GetMilestones(id, level, PreviewRows);
#endif
        return BibleAbilityResolver.GetMilestones(id, level);
    }

    public static void ApplyStyle(GameObject root)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            t.enableAutoSizing = false;
            t.fontSize = 57f;
        }
        foreach (var img in root.GetComponentsInChildren<Image>(true))
            img.pixelsPerUnitMultiplier = 0.1666667f;
    }

    public static string ValueText(BibleAbilityMilestone m)
    {
        if (!BibleAbilityRuleCatalog.Default.TryGetRule(m.EffectKey, out var rule)) return string.Empty;
        float v = m.Value;
        var ci = CultureInfo.InvariantCulture;
        switch (rule.Unit)
        {
            case BibleAbilityValueUnit.Switch: return string.Empty;
            case BibleAbilityValueUnit.Ratio: return (100f * v).ToString("0.##", ci) + "%";
            case BibleAbilityValueUnit.Multiplier: return ((v - 1f) * 100f).ToString("+0.##;-0.##;0", ci) + "%";
            case BibleAbilityValueUnit.Seconds: return v.ToString("0.##", ci) + "s";
            default: return v.ToString("0.##", ci);
        }
    }

    private static string Description(BibleAbilityMilestone m)
    {
        string template = MenuDetailPanel.GetLocalized(m.DescriptionKey, "");
        if (string.IsNullOrWhiteSpace(template)) return "";
        try { return string.Format(CultureInfo.InvariantCulture, template, ValueText(m)); }
        catch (FormatException) { return ""; }
    }

    public static void LabRows(int id, int level, out string five, out string ten)
    {
        five = ten = "";
        foreach (var m in Milestones(id, level))
        {
            string desc = Description(m);
            if (string.IsNullOrWhiteSpace(desc)) continue;
            var state = LabState(m, level);
            string text = $"<color={state.color}>Lv.{m.UnlockLevel} [{MenuDetailPanel.GetLocalized(state.key, "")}] {desc}</color>";
            if (m.UnlockLevel == 5) five = text;
            if (m.UnlockLevel == 10) ten = text;
        }
    }

    public static (string key, string color) LabState(BibleAbilityMilestone m, int level)
    {
        if (m.IsSuperseded) return ("LAB_REPLACED", "#B0B8C8");
        if (m.IsActive) return ("BIBLE_UI_ACTIVE", "#97ED9A");
        if (m.UnlockLevel == level + 1) return ("BIBLE_UI_NEXT", "#FFD866");
        return ("BIBLE_UI_LOCKED", "#B6B6B6");
    }

    public static string Lines(int id, int level)
    {
        var result = new StringBuilder();
        foreach (var m in Milestones(id, level))
        {
            string desc = Description(m);
            if (string.IsNullOrWhiteSpace(desc)) continue;
            string state = m.IsSuperseded ? MenuDetailPanel.GetLocalized("BIBLE_UI_REPLACED", "Upgraded")
                : m.IsLocked ? MenuDetailPanel.GetLocalized("BIBLE_UI_LOCKED", "Locked")
                : MenuDetailPanel.GetLocalized("BIBLE_UI_ACTIVE", "Active");
            string color = m.IsSuperseded ? "#B0B8C8" : m.IsLocked ? "#A0A0A0" :
                m.UnlockLevel == 10 ? "#FFD866" : "#6BFF7B";
            if (result.Length != 0) result.Append('\n');
            result.Append("<color=").Append(color).Append(">Lv.").Append(m.UnlockLevel)
                  .Append(" [").Append(state).Append("] ").Append(desc).Append("</color>");
        }
        return result.ToString();
    }

    public static string UnlockLine(int id, int level)
    {
        if (level != 4 && level != 9) return "";
        foreach (var m in Milestones(id, level))
        {
            if (m.UnlockLevel != level + 1 || !m.IsLocked) continue;
            string text = Description(m);
            if (text.Length > 0)
                return "Lv." + m.UnlockLevel + " " + MenuDetailPanel.GetLocalized("BIBLE_UI_UNLOCK", "Unlock") + " · " + text;
        }
        return "";
    }
}

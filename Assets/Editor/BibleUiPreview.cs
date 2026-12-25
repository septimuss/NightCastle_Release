#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BibleUiPreview
{
    [MenuItem("Tools/Bible/UI Preview/Show sample effects")]
    private static void Enable()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Enter Play Mode first."); return; }
        var rows = new Dictionary<(int, int), BibleAbilityDefinition>();
        void Add(int id, int level, BibleAbilityEffectKey key, float amount)
        {
            rows.Add((id, level), new BibleAbilityDefinition(id, level, key, amount, $"BIBLE_{id}_L{level}"));
        }
        Add(25,5,BibleAbilityEffectKey.RayCleanse,1);
        Add(25,10,BibleAbilityEffectKey.RayWidthScale,1.25f);
        Add(26,5,BibleAbilityEffectKey.InstantHealRatio,0.10f);
        Add(26,10,BibleAbilityEffectKey.InstantHealRatio,0.15f);
        Add(27,5,BibleAbilityEffectKey.PierceBonus,0.15f);
        Add(27,10,BibleAbilityEffectKey.PierceCap,3);
        Add(28,5,BibleAbilityEffectKey.OrbitCleanseCount,1);
        Add(28,10,BibleAbilityEffectKey.OrbitLaunch,1);
        Add(29,5,BibleAbilityEffectKey.ReflectBonus,0.20f);
        Add(29,10,BibleAbilityEffectKey.ReflectCap,3);
        Add(30,5,BibleAbilityEffectKey.RiskDurationBonus,2);
        Add(30,10,BibleAbilityEffectKey.RiskDefLossCap,0.75f);
        BibleAbilityTextFormatter.PreviewRows = rows;
        Refresh();
    }

    [MenuItem("Tools/Bible/UI Preview/Restore actual effects")]
    private static void Disable()
    {
        BibleAbilityTextFormatter.PreviewRows = null;
        if (Application.isPlaying) Refresh();
    }

    private static void Refresh()
    {
        foreach (var menu in Object.FindObjectsByType<BibleEquipPanel>(FindObjectsSortMode.None))
            menu.RefreshDisplay();
        foreach (var lab in Object.FindObjectsByType<LaboratoryManager>(FindObjectsSortMode.None))
            lab.RefreshDetails();
    }
}
#endif

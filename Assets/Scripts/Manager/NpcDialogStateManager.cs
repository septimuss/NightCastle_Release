using System;
using System.Collections.Generic;
using UnityEngine;

public class NpcDialogStateManager : MonoBehaviour
{
    private static NpcDialogStateManager instance;

    public static NpcDialogStateManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<NpcDialogStateManager>();
            }

            return instance;
        }
    }

    [Header("Manager")]
    [SerializeField] private bool dontDestroyOnLoad = true;
    [SerializeField] private bool logMissingRules = false;

    [Header("NPC Dialog Rule Sets")]
    [SerializeField] private List<NpcDialogRuleSet> ruleSets = new List<NpcDialogRuleSet>();

    private readonly Dictionary<string, NpcDialogRuleSet> ruleSetByKey = new Dictionary<string, NpcDialogRuleSet>(StringComparer.OrdinalIgnoreCase);
    private bool cacheDirty = true;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        if (dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }

        BuildCache();
    }

    private void OnValidate()
    {
        cacheDirty = true;
    }

    public int ResolveDialogGroupId(string dialogKey, int defaultGroupId)
    {
        BuildCacheIfNeeded();

        NpcDialogRuleSet ruleSet = FindRuleSet(dialogKey, defaultGroupId);
        if (ruleSet == null)
        {
            if (logMissingRules && !string.IsNullOrEmpty(dialogKey))
            {
                Debug.Log($"NpcDialogStateManager: No rule set found for '{dialogKey}'. Using default group id {defaultGroupId}.");
            }

            return defaultGroupId;
        }

        return ruleSet.Resolve(defaultGroupId);
    }

    public void CompleteDialog(string dialogKey, int defaultGroupId, int resolvedGroupId)
    {
        BuildCacheIfNeeded();

        NpcDialogRuleSet ruleSet = FindRuleSet(dialogKey, defaultGroupId);
        if (ruleSet == null) return;

        ruleSet.Complete(resolvedGroupId);
    }

    private NpcDialogRuleSet FindRuleSet(string dialogKey, int defaultGroupId)
    {
        if (!string.IsNullOrEmpty(dialogKey) && ruleSetByKey.TryGetValue(dialogKey, out NpcDialogRuleSet ruleSet))
        {
            return ruleSet;
        }

        if (defaultGroupId > 0)
        {
            for (int i = 0; i < ruleSets.Count; i++)
            {
                NpcDialogRuleSet candidate = ruleSets[i];
                if (candidate != null && candidate.BaseDialogGroupId == defaultGroupId)
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private void BuildCacheIfNeeded()
    {
        if (cacheDirty)
        {
            BuildCache();
        }
    }

    private void BuildCache()
    {
        ruleSetByKey.Clear();

        for (int i = 0; i < ruleSets.Count; i++)
        {
            NpcDialogRuleSet ruleSet = ruleSets[i];
            if (ruleSet == null || string.IsNullOrEmpty(ruleSet.DialogKey)) continue;

            if (!ruleSetByKey.ContainsKey(ruleSet.DialogKey))
            {
                ruleSetByKey.Add(ruleSet.DialogKey, ruleSet);
            }
        }

        cacheDirty = false;
    }
}

[Serializable]
public class NpcDialogRuleSet
{
    [SerializeField] private string dialogKey;
    [SerializeField] private int baseDialogGroupId;
    [SerializeField] private List<NpcDialogRule> rules = new List<NpcDialogRule>();

    public string DialogKey => dialogKey;
    public int BaseDialogGroupId => baseDialogGroupId;

    public int Resolve(int defaultGroupId)
    {
        int selectedGroupId = defaultGroupId;
        int selectedPriority = int.MinValue;
        int selectedIndex = int.MaxValue;

        for (int i = 0; i < rules.Count; i++)
        {
            NpcDialogRule rule = rules[i];
            if (rule == null || !rule.IsValid) continue;
            if (!rule.IsMatch()) continue;

            bool hasHigherPriority = rule.Priority > selectedPriority;
            bool hasSamePriorityButEarlier = rule.Priority == selectedPriority && i < selectedIndex;

            if (hasHigherPriority || hasSamePriorityButEarlier)
            {
                selectedGroupId = rule.DialogGroupId;
                selectedPriority = rule.Priority;
                selectedIndex = i;
            }
        }

        return selectedGroupId;
    }

    public void Complete(int resolvedGroupId)
    {
        for (int i = 0; i < rules.Count; i++)
        {
            NpcDialogRule rule = rules[i];
            if (rule == null) continue;
            if (rule.DialogGroupId != resolvedGroupId) continue;

            rule.Complete();
        }
    }
}

[Serializable]
public class NpcDialogRule
{
    [SerializeField] private string memo;
    [SerializeField] private int priority;
    [SerializeField] private int dialogGroupId;
    [SerializeField] private bool consumeAfterDialog;
    [SerializeField] private int consumeInteractionId;
    [SerializeField] private List<NpcDialogCondition> conditions = new List<NpcDialogCondition>();

    public int Priority => priority;
    public int DialogGroupId => dialogGroupId;
    public bool IsValid => dialogGroupId > 0;

    public bool IsMatch()
    {
        if (consumeAfterDialog && consumeInteractionId > 0 && IsInteractionCompleted(consumeInteractionId))
        {
            return false;
        }

        for (int i = 0; i < conditions.Count; i++)
        {
            NpcDialogCondition condition = conditions[i];
            if (condition == null) continue;
            if (!condition.Evaluate()) return false;
        }

        return true;
    }

    public void Complete()
    {
        if (!consumeAfterDialog || consumeInteractionId <= 0) return;
        if (DataBase.Instance == null) return;

        DataBase.Instance.MarkInteractionAsCompleted(consumeInteractionId);
    }

    private bool IsInteractionCompleted(int interactionId)
    {
        if (DataBase.Instance == null || DataBase.Instance.interactions == null) return false;

        Interaction interaction = DataBase.Instance.interactions.Find(x => x.id == interactionId);
        return interaction != null && interaction.active;
    }
}

[Serializable]
public class NpcDialogCondition
{
    [SerializeField] private NpcDialogConditionType type = NpcDialogConditionType.Always;
    [SerializeField] private bool expectedBool = true;
    [SerializeField] private string stringKey;
    [SerializeField] private int intValue;
    [SerializeField] private SpecialAbilityFlag specialAbilityFlag;

    public bool Evaluate()
    {
        DataBase dataBase = DataBase.Instance;

        switch (type)
        {
            case NpcDialogConditionType.Always:
                return expectedBool;
            case NpcDialogConditionType.TransmissionActive:
                return dataBase != null && dataBase.transmissionActive == expectedBool;
            case NpcDialogConditionType.IntroClear:
                return dataBase != null && dataBase.introClear == expectedBool;
            case NpcDialogConditionType.NightBossActive:
                return dataBase != null && dataBase.nightBossActive == expectedBool;
            case NpcDialogConditionType.NightBossMeet:
                return dataBase != null && dataBase.nightBossMeet == expectedBool;
            case NpcDialogConditionType.PlayerDead:
                return dataBase != null && dataBase.isPlayerDead == expectedBool;
            case NpcDialogConditionType.HasReviveToday:
                return dataBase != null && dataBase.hasReviveToday == expectedBool;
            case NpcDialogConditionType.BossDefeated:
                return dataBase != null && dataBase.IsBossDefeated(stringKey) == expectedBool;
            case NpcDialogConditionType.WaveCleared:
                return dataBase != null && dataBase.IsWaveCleared(stringKey) == expectedBool;
            case NpcDialogConditionType.ShopOpened:
                return dataBase != null && dataBase.IsShopOpened(stringKey) == expectedBool;
            case NpcDialogConditionType.InteractionCompleted:
                return IsInteractionCompleted(dataBase, intValue) == expectedBool;
            case NpcDialogConditionType.SpecialAbilityActive:
                return IsSpecialAbilityActive(dataBase, specialAbilityFlag) == expectedBool;
            case NpcDialogConditionType.PlayerLevelAtLeast:
                return dataBase != null && dataBase.playerStats.level >= intValue == expectedBool;
            case NpcDialogConditionType.CurrentDayAtLeast:
                return WorldTime.WorldTime.Instance != null && WorldTime.WorldTime.Instance.currentTime.days >= intValue == expectedBool;
            case NpcDialogConditionType.CurrentHourAtLeast:
                return WorldTime.WorldTime.Instance != null && WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours >= intValue == expectedBool;
            case NpcDialogConditionType.CurrentHourLessThan:
                return WorldTime.WorldTime.Instance != null && WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours < intValue == expectedBool;
            default:
                return false;
        }
    }

    private bool IsInteractionCompleted(DataBase dataBase, int interactionId)
    {
        if (dataBase == null || dataBase.interactions == null || interactionId <= 0) return false;

        Interaction interaction = dataBase.interactions.Find(x => x.id == interactionId);
        return interaction != null && interaction.active;
    }

    private bool IsSpecialAbilityActive(DataBase dataBase, SpecialAbilityFlag flag)
    {
        if (dataBase == null) return false;

        switch (flag)
        {
            case SpecialAbilityFlag.SPInterval:
                return dataBase.activateSPInterval;
            case SpecialAbilityFlag.CastingTime:
                return dataBase.activateCastingTime;
            case SpecialAbilityFlag.DoubleJump:
                return dataBase.activateDoubleJump;
            case SpecialAbilityFlag.Dash:
                return dataBase.activateDash;
            case SpecialAbilityFlag.AirDash:
                return dataBase.activateAirDash;
            case SpecialAbilityFlag.JumpDash:
                return dataBase.activateJumpDash;
            case SpecialAbilityFlag.StaminaInterval:
                return dataBase.activateStaminaInterval;
            case SpecialAbilityFlag.Lamp:
                return dataBase.activateLamp;
            case SpecialAbilityFlag.BreakWall:
                return dataBase.activateBreakWall;
            case SpecialAbilityFlag.Revive:
                return dataBase.activateRevive;
            case SpecialAbilityFlag.ImmotalKill:
                return dataBase.activateImmotalKill;
            default:
                return false;
        }
    }
}

public enum NpcDialogConditionType
{
    Always,
    TransmissionActive,
    IntroClear,
    NightBossActive,
    NightBossMeet,
    PlayerDead,
    HasReviveToday,
    BossDefeated,
    WaveCleared,
    ShopOpened,
    InteractionCompleted,
    SpecialAbilityActive,
    PlayerLevelAtLeast,
    CurrentDayAtLeast,
    CurrentHourAtLeast,
    CurrentHourLessThan
}

public enum SpecialAbilityFlag
{
    SPInterval,
    CastingTime,
    DoubleJump,
    Dash,
    AirDash,
    JumpDash,
    StaminaInterval,
    Lamp,
    BreakWall,
    Revive,
    ImmotalKill
}

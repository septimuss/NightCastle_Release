using System;
using System.Collections.Generic;
using UnityEngine;

public class NPCDialogManager : Singleton<NPCDialogManager>
{
    [Header("Dynamic NPC Dialog Rules")]
    [SerializeField] private List<NPCDialogRule> dialogRules = new List<NPCDialogRule>();

    public static int ResolveDialogGroupIdForUI(int defaultDialogGroupId, string contextKey = "")
    {
        NPCDialogManager npcDialogManager = UnityEngine.Object.FindFirstObjectByType<NPCDialogManager>();
        if (npcDialogManager == null)
        {
            return defaultDialogGroupId;
        }

        return npcDialogManager.ResolveDialogGroupId(defaultDialogGroupId, contextKey);
    }

    public static void ShowUIDialog(int defaultDialogGroupId, bool pauseGame, Action action = null, string contextKey = "")
    {
        if (defaultDialogGroupId <= 0)
        {
            action?.Invoke();
            return;
        }

        int resolvedDialogGroupId = ResolveDialogGroupIdForUI(defaultDialogGroupId, contextKey);
        DialogUI.Instance.DialogDataGenerete(resolvedDialogGroupId, pauseGame, action);
        DialogUI.Instance.ShowDialog();
    }

    public int EvaluateFirstTimeDialog(int defaultDialogGroupId)
    {
        return ResolveDialogGroupId(defaultDialogGroupId, string.Empty);
    }

    public int EvaluateFirstTimeDialog(int defaultDialogGroupId, string contextKey)
    {
        return ResolveDialogGroupId(defaultDialogGroupId, contextKey);
    }

    public int ResolveDialogGroupId(int defaultDialogGroupId)
    {
        return ResolveDialogGroupId(defaultDialogGroupId, string.Empty);
    }

    public int ResolveDialogGroupId(int defaultDialogGroupId, string contextKey)
    {
        if (dialogRules == null || dialogRules.Count == 0)
        {
            return defaultDialogGroupId;
        }

        NPCDialogRule bestRule = null;
        int bestPriority = int.MinValue;

        for (int i = 0; i < dialogRules.Count; i++)
        {
            NPCDialogRule rule = dialogRules[i];
            if (rule == null || !rule.IsMatch(defaultDialogGroupId, contextKey))
            {
                continue;
            }

            // 우선순위가 같으면 리스트에서 뒤에 있는 규칙이 이긴다.
            // 인스펙터에서 아래쪽 규칙으로 임시 덮어쓰기를 하기 쉽게 하기 위함.
            if (bestRule == null || rule.priority >= bestPriority)
            {
                bestRule = rule;
                bestPriority = rule.priority;
            }
        }

        if (bestRule == null || bestRule.overrideDialogGroupId <= 0)
        {
            return defaultDialogGroupId;
        }

        return bestRule.overrideDialogGroupId;
    }
}

[Serializable]
public class NPCDialogRule
{
    public string ruleName;

    [Tooltip("이 값이 0이면 모든 기본 dialog group id에 대해 검사합니다.")]
    public int baseDialogGroupId;

    [Tooltip("비워두면 contextKey를 구분하지 않습니다. NPC별 구분이 필요하면 DialogManager 또는 UI Manager의 dialogContextKey와 맞추세요.")]
    public string contextKey;

    public int overrideDialogGroupId;
    public int priority;
    public List<NPCDialogCondition> conditions = new List<NPCDialogCondition>();

    public bool IsMatch(int currentDialogGroupId, string currentContextKey)
    {
        if (baseDialogGroupId > 0 && baseDialogGroupId != currentDialogGroupId)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(contextKey) && !string.Equals(contextKey, currentContextKey, StringComparison.Ordinal))
        {
            return false;
        }

        if (conditions == null || conditions.Count == 0)
        {
            return true;
        }

        for (int i = 0; i < conditions.Count; i++)
        {
            NPCDialogCondition condition = conditions[i];
            if (condition == null || !condition.Evaluate())
            {
                return false;
            }
        }

        return true;
    }
}

[Serializable]
public class NPCDialogCondition
{
    private static readonly string[] InteractionIdMemberNames =
    {
        "interactionId",
        "interactionID",
        "id",
        "ID"
    };

    public NPCDialogConditionType conditionType = NPCDialogConditionType.Always;

    [Tooltip("bool/dictionary 계열 조건에서 기대하는 값입니다.")]
    public bool expectedBool = true;

    [Tooltip("itemId, interactionId, wallId, moverId, level, day, hour 등 숫자 조건에 사용합니다.")]
    public int intValue;

    [Tooltip("bossId, sceneName, shopId 등 문자열 키 조건에 사용합니다.")]
    public string stringKey;

    [Tooltip("Count/Level 계열 조건에서 비교 기준값으로 사용합니다.")]
    public int compareValue = 1;

    [Tooltip("체크하면 최종 판정 결과를 반전합니다.")]
    public bool invert;

    public bool Evaluate()
    {
        bool result = EvaluateInternal();
        return invert ? !result : result;
    }

    private bool EvaluateInternal()
    {
        DataBase db = DataBase.Instance;

        switch (conditionType)
        {
            case NPCDialogConditionType.Always:
                return true;

            case NPCDialogConditionType.IntroClear:
                return db.introClear == expectedBool;
            case NPCDialogConditionType.TransmissionActive:
                return db.transmissionActive == expectedBool;
            case NPCDialogConditionType.NightBossMeet:
                return db.nightBossMeet == expectedBool;
            case NPCDialogConditionType.Demo:
                return db.demo == expectedBool;
            case NPCDialogConditionType.PlayerDead:
                return db.isPlayerDead == expectedBool;
            case NPCDialogConditionType.HasReviveToday:
                return db.hasReviveToday == expectedBool;

            case NPCDialogConditionType.ActivateSPInterval:
                return db.activateSPInterval == expectedBool;
            case NPCDialogConditionType.ActivateCastingTime:
                return db.activateCastingTime == expectedBool;
            case NPCDialogConditionType.ActivateDoubleJump:
                return db.activateDoubleJump == expectedBool;
            case NPCDialogConditionType.ActivateDash:
                return db.activateDash == expectedBool;
            case NPCDialogConditionType.ActivateAirDash:
                return db.activateAirDash == expectedBool;
            case NPCDialogConditionType.ActivateJumpDash:
                return db.activateJumpDash == expectedBool;
            case NPCDialogConditionType.ActivateStaminaInterval:
                return db.activateStaminaInterval == expectedBool;
            case NPCDialogConditionType.ActivateLamp:
                return db.activateLamp == expectedBool;
            case NPCDialogConditionType.ActivateBreakWall:
                return db.activateBreakWall == expectedBool;
            case NPCDialogConditionType.ActivateRevive:
                return db.activateRevive == expectedBool;
            case NPCDialogConditionType.ActivateImmotalKill:
                return db.activateImmotalKill == expectedBool;

            case NPCDialogConditionType.SoulFull:
                return (db.currentSoul >= db.maxSoul) == expectedBool;
            case NPCDialogConditionType.PlayerLevelAtLeast:
                return db.playerStats.level >= intValue;
            case NPCDialogConditionType.PlayerLevelAtMost:
                return db.playerStats.level <= intValue;
            case NPCDialogConditionType.CurrentDayAtLeast:
                return WorldTime.WorldTime.Instance.currentTime.days >= intValue;
            case NPCDialogConditionType.CurrentDayAtMost:
                return WorldTime.WorldTime.Instance.currentTime.days <= intValue;
            case NPCDialogConditionType.CurrentHourAtLeast:
                return WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours >= intValue;
            case NPCDialogConditionType.CurrentHourAtMost:
                return WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours <= intValue;

            case NPCDialogConditionType.HasItem:
                return (db.inventoryItems != null && db.inventoryItems.ContainsKey(intValue)) == expectedBool;
            case NPCDialogConditionType.BodyItemCountAtLeast:
                return db.bodyItemCounts != null && db.bodyItemCounts.TryGetValue(intValue, out int bodyItemCount) && bodyItemCount >= compareValue;
            case NPCDialogConditionType.BibleLevelAtLeast:
                return db.GetBibleLevel(intValue) >= compareValue;
            case NPCDialogConditionType.WeaponLevelAtLeast:
                return db.GetWeaponLevel(intValue) >= compareValue;

            case NPCDialogConditionType.InteractionCompleted:
                return IsInteractionCompleted(db, intValue) == expectedBool;
            case NPCDialogConditionType.DestroyedWall:
                return TryGetBool(db.destroyedWalls, intValue) == expectedBool;
            case NPCDialogConditionType.DefeatedBoss:
                return TryGetBool(db.defeatedBosses, stringKey) == expectedBool;
            case NPCDialogConditionType.ClearedWave:
                return TryGetBool(db.clearedWaves, stringKey) == expectedBool;
            case NPCDialogConditionType.OpenedShop:
                return TryGetBool(db.openedShops, stringKey) == expectedBool;
            case NPCDialogConditionType.TriggeredMover:
                return TryGetBool(db.triggeredMovers, intValue) == expectedBool;
        }

        return false;
    }

    private static bool TryGetBool(Dictionary<int, bool> dict, int key)
    {
        return dict != null && dict.TryGetValue(key, out bool value) && value;
    }

    private static bool TryGetBool(Dictionary<string, bool> dict, string key)
    {
        return dict != null && !string.IsNullOrEmpty(key) && dict.TryGetValue(key, out bool value) && value;
    }

    private static bool IsInteractionCompleted(DataBase db, int interactionId)
    {
        if (db.interactions == null)
        {
            return false;
        }

        for (int i = 0; i < db.interactions.Count; i++)
        {
            object interaction = db.interactions[i];
            if (TryGetInteractionId(interaction, out int id) && id == interactionId)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetInteractionId(object interaction, out int id)
    {
        id = 0;
        if (interaction == null)
        {
            return false;
        }

        Type type = interaction.GetType();
        for (int i = 0; i < InteractionIdMemberNames.Length; i++)
        {
            string memberName = InteractionIdMemberNames[i];

            var field = type.GetField(memberName);
            if (field != null && field.FieldType == typeof(int))
            {
                id = (int)field.GetValue(interaction);
                return true;
            }

            var property = type.GetProperty(memberName);
            if (property != null && property.PropertyType == typeof(int))
            {
                id = (int)property.GetValue(interaction);
                return true;
            }
        }

        return false;
    }
}

public enum NPCDialogConditionType
{
    Always,

    IntroClear,
    TransmissionActive,
    NightBossMeet,
    Demo,
    PlayerDead,
    HasReviveToday,

    ActivateSPInterval,
    ActivateCastingTime,
    ActivateDoubleJump,
    ActivateDash,
    ActivateAirDash,
    ActivateJumpDash,
    ActivateStaminaInterval,
    ActivateLamp,
    ActivateBreakWall,
    ActivateRevive,
    ActivateImmotalKill,

    SoulFull,
    PlayerLevelAtLeast,
    PlayerLevelAtMost,
    CurrentDayAtLeast,
    CurrentDayAtMost,
    CurrentHourAtLeast,
    CurrentHourAtMost,

    HasItem,
    BodyItemCountAtLeast,
    BibleLevelAtLeast,
    WeaponLevelAtLeast,

    InteractionCompleted,
    DestroyedWall,
    DefeatedBoss,
    ClearedWave,
    OpenedShop,
    TriggeredMover
}
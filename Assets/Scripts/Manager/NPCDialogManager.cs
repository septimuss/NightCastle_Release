using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class NPCDialogManager : Singleton<NPCDialogManager>
{
    private const string DialogInfoResourcePath = "NpcDialogInfo";

    private static List<NPCDialogRule> cachedDialogRules;
    private static bool isCsvLoaded;

    private List<NPCDialogRule> dialogRules = new List<NPCDialogRule>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCache()
    {
        cachedDialogRules = null;
        isCsvLoaded = false;
    }

    private void Awake()
    {
        EnsureDialogRulesLoaded();
    }

    public static int ResolveDialogGroupIdForUI(int defaultDialogGroupId, string contextKey = "")
    {
        NPCDialogRule bestRule = ResolveMatchingRuleForUI(defaultDialogGroupId, contextKey);
        if (bestRule == null || bestRule.overrideDialogGroupId <= 0)
        {
            return defaultDialogGroupId;
        }

        return bestRule.overrideDialogGroupId;
    }

    public static void ShowUIDialog(int defaultDialogGroupId, bool pauseGame, Action action = null, string contextKey = "")
    {
        if (defaultDialogGroupId <= 0)
        {
            action?.Invoke();
            return;
        }

        NPCDialogRule bestRule = ResolveMatchingRuleForUI(defaultDialogGroupId, contextKey);
        int resolvedDialogGroupId = bestRule != null && bestRule.overrideDialogGroupId > 0
            ? bestRule.overrideDialogGroupId
            : defaultDialogGroupId;

        if (bestRule != null && bestRule.playOnce && bestRule.overrideDialogGroupId > 0)
        {
            RecordPlayOnceInteraction(bestRule.overrideDialogGroupId);
        }

        DialogUI.Instance.DialogDataGenerete(resolvedDialogGroupId, pauseGame, action);
        DialogUI.Instance.ShowDialog();
    }

    public void ReloadDialogRulesFromCsv()
    {
        cachedDialogRules = LoadDialogRulesFromCsv();
        isCsvLoaded = true;
        dialogRules = cachedDialogRules;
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
        NPCDialogRule bestRule = ResolveMatchingRule(defaultDialogGroupId, contextKey);
        if (bestRule == null || bestRule.overrideDialogGroupId <= 0)
        {
            return defaultDialogGroupId;
        }

        return bestRule.overrideDialogGroupId;
    }

    private NPCDialogRule ResolveMatchingRule(int defaultDialogGroupId, string contextKey)
    {
        EnsureDialogRulesLoaded();
        return ResolveMatchingRuleInternal(dialogRules, defaultDialogGroupId, contextKey);
    }

    private static NPCDialogRule ResolveMatchingRuleForUI(int defaultDialogGroupId, string contextKey)
    {
        NPCDialogManager npcDialogManager = UnityEngine.Object.FindFirstObjectByType<NPCDialogManager>();
        if (npcDialogManager != null)
        {
            return npcDialogManager.ResolveMatchingRule(defaultDialogGroupId, contextKey);
        }

        EnsureStaticDialogRulesLoaded();
        return ResolveMatchingRuleInternal(cachedDialogRules, defaultDialogGroupId, contextKey);
    }

    private static void RecordPlayOnceInteraction(int dialogGroupId)
    {
        if (dialogGroupId <= 0 || DataBase.Instance == null || DataBase.Instance.interactions == null)
        {
            return;
        }

        if (NPCDialogCondition.IsInteractionCompleted(DataBase.Instance, dialogGroupId))
        {
            return;
        }

        var interaction = new Interaction
        {
            id = dialogGroupId,
            active = false,
            loop = false
        };
        DataBase.Instance.interactions.Add(interaction);
    }

    private void EnsureDialogRulesLoaded()
    {
        EnsureStaticDialogRulesLoaded();
        dialogRules = cachedDialogRules;
    }

    private static void EnsureStaticDialogRulesLoaded()
    {
        if (!isCsvLoaded || cachedDialogRules == null)
        {
            cachedDialogRules = LoadDialogRulesFromCsv();
            isCsvLoaded = true;
        }
    }

    private static NPCDialogRule ResolveMatchingRuleInternal(List<NPCDialogRule> rules, int defaultDialogGroupId, string contextKey)
    {
        if (rules == null || rules.Count == 0)
        {
            return null;
        }

        NPCDialogRule bestRule = null;
        int bestPriority = int.MinValue;

        for (int i = 0; i < rules.Count; i++)
        {
            NPCDialogRule rule = rules[i];
            if (rule == null || !rule.IsMatch(defaultDialogGroupId, contextKey))
            {
                continue;
            }

            // 우선순위가 같으면 리스트에서 뒤에 있는 규칙이 이긴다.
            // CSV에서 아래쪽 규칙으로 임시 덮어쓰기를 하기 쉽게 하기 위함.
            if (bestRule == null || rule.priority >= bestPriority)
            {
                bestRule = rule;
                bestPriority = rule.priority;
            }
        }

        return bestRule;
    }

    private static List<NPCDialogRule> LoadDialogRulesFromCsv()
    {
        TextAsset csvAsset = Resources.Load<TextAsset>(DialogInfoResourcePath);
        if (csvAsset == null)
        {
            Debug.LogWarning($"[NPCDialogManager] Failed to load CSV at Resources/{DialogInfoResourcePath}.csv");
            return new List<NPCDialogRule>();
        }

        List<NPCDialogRule> parsedRules = ParseDialogRulesFromCsv(csvAsset.text);
        if (parsedRules.Count == 0)
        {
            Debug.LogWarning($"[NPCDialogManager] No valid dialog rules found in Resources/{DialogInfoResourcePath}.csv");
        }

        return parsedRules;
    }

    private static List<NPCDialogRule> ParseDialogRulesFromCsv(string csvText)
    {
        List<NPCDialogRule> rules = new List<NPCDialogRule>();
        if (string.IsNullOrEmpty(csvText))
        {
            return rules;
        }

        if (csvText[0] == '\uFEFF')
        {
            csvText = csvText.Substring(1);
        }

        Dictionary<string, NPCDialogRule> ruleById = new Dictionary<string, NPCDialogRule>(StringComparer.Ordinal);
        string[] lines = csvText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

        for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            if (lineIndex == 0)
            {
                continue;
            }

            string rawLine = lines[lineIndex];
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            if (rawLine.TrimStart().StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (rawLine.EndsWith("\r", StringComparison.Ordinal))
            {
                rawLine = rawLine.Substring(0, rawLine.Length - 1);
            }

            List<string> fields = SplitCsvLine(rawLine);
            string ruleId = GetField(fields, 0).Trim();
            if (string.IsNullOrEmpty(ruleId))
            {
                Debug.LogWarning($"[NPCDialogManager] Skipping CSV line {lineIndex + 1}: missing RuleId.");
                continue;
            }

            string conditionTypeRaw = GetField(fields, 7).Trim();
            bool hasCondition = !string.IsNullOrEmpty(conditionTypeRaw);
            NPCDialogConditionType parsedConditionType = NPCDialogConditionType.Always;

            if (hasCondition)
            {
                if (!Enum.TryParse(conditionTypeRaw, true, out parsedConditionType) ||
                    !Enum.IsDefined(typeof(NPCDialogConditionType), parsedConditionType))
                {
                    Debug.LogWarning($"[NPCDialogManager] Skipping CSV line {lineIndex + 1} (RuleId={ruleId}): invalid ConditionType '{conditionTypeRaw}'.");
                    continue;
                }
            }

            if (!ruleById.TryGetValue(ruleId, out NPCDialogRule rule))
            {
                rule = new NPCDialogRule
                {
                    ruleName = GetField(fields, 1),
                    contextKey = GetField(fields, 2).Trim(),
                    baseDialogGroupId = ParseInt(GetField(fields, 3), 0),
                    overrideDialogGroupId = ParseInt(GetField(fields, 4), 0),
                    priority = ParseInt(GetField(fields, 5), 0),
                    playOnce = ParseBool(GetField(fields, 6), false),
                    conditions = new List<NPCDialogCondition>()
                };

                ruleById.Add(ruleId, rule);
                rules.Add(rule);
            }

            if (hasCondition)
            {
                NPCDialogCondition condition = new NPCDialogCondition
                {
                    conditionType = parsedConditionType,
                    expectedBool = ParseBool(GetField(fields, 8), true),
                    intValue = ParseInt(GetField(fields, 9), 0),
                    stringKey = GetField(fields, 10).Trim(),
                    compareValue = ParseInt(GetField(fields, 11), 1),
                    invert = ParseBool(GetField(fields, 12), false)
                };

                rule.conditions.Add(condition);
            }
        }

        return rules;
    }

    private static List<string> SplitCsvLine(string line)
    {
        List<string> fields = new List<string>();
        if (line == null)
        {
            return fields;
        }

        StringBuilder current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else
            {
                if (c == '"' && current.Length == 0)
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    fields.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
        }

        fields.Add(current.ToString());
        return fields;
    }

    private static string GetField(List<string> fields, int index)
    {
        if (fields == null || index < 0 || index >= fields.Count)
        {
            return string.Empty;
        }

        return fields[index] ?? string.Empty;
    }

    private static int ParseInt(string raw, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            return parsed;
        }

        return defaultValue;
    }

    private static bool ParseBool(string raw, bool defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        string trimmed = raw.Trim();
        if (bool.TryParse(trimmed, out bool parsed))
        {
            return parsed;
        }

        if (trimmed == "1")
        {
            return true;
        }

        if (trimmed == "0")
        {
            return false;
        }

        return defaultValue;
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
    public bool playOnce;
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

        if (playOnce && overrideDialogGroupId > 0 && DataBase.Instance != null &&
            NPCDialogCondition.IsInteractionCompleted(DataBase.Instance, overrideDialogGroupId))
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

    internal static bool IsInteractionCompleted(DataBase db, int interactionId)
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
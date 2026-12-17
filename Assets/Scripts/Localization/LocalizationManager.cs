using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

public interface ILocalizationTarget
{
    void ApplyLocalizationSnapshot(LocalizationTableSnapshot snapshot);
}

public sealed class LocalizationTableSnapshot
{
    public LanguageDefinition Language;
    public LanguageDefinition FallbackLanguage;
    public TMP_FontAsset FontAsset;
    public List<StringText> Strings;
    public List<DialogText> Dialogs;
    public Dictionary<EStringType, StringText> StringByEnum;
    public Dictionary<int, StringText> StringById;
    public Dictionary<int, DialogText> DialogById;
    public Dictionary<EStringType, string> FallbackStringByEnum;
    public Dictionary<int, string> FallbackStringById;
    public Dictionary<int, string> FallbackDialogById;
}

/// <summary>
/// 언어 설정(LanguageConfig.csv) 및 분리 CSV 로딩·원자적 교체를 담당하는 경량 런타임 서비스.
/// Parser와 순환 의존 없이 ILocalizationTarget을 통해 데이터를 원자적으로 교체한다.
/// </summary>
public static class LocalizationManager
{
    public const int DefaultLanguageId = 0;
    public const string DefaultLanguageCode = "EN";
    public const string LocalizationResourceRoot = "Localization";
    public const string StringTextResourceName = "StringText";
    public const string DialogTextResourceName = "DialogText";

    private sealed class RawStringRow
    {
        public int StringId;
        public string RawEnum;
        public bool HasValidEnum;
        public EStringType StringType;
        public string Text;
    }

    private sealed class RawDialogRow
    {
        public int DialogId;
        public int GroupId;
        public int CharacterId;
        public EEmotionType Emotion;
        public string Text;
    }

    private static bool isInitialized;
    private static readonly List<LanguageDefinition> allLanguages = new List<LanguageDefinition>();
    private static readonly List<LanguageDefinition> enabledLanguages = new List<LanguageDefinition>();
    private static readonly Dictionary<int, LanguageDefinition> languagesById = new Dictionary<int, LanguageDefinition>();
    private static readonly Dictionary<string, LanguageDefinition> languagesByCode =
        new Dictionary<string, LanguageDefinition>(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> loggedWarnings = new HashSet<string>(StringComparer.Ordinal);
    private static Func<string, string> customResourceTextLoader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnSubsystemRegistration()
    {
        Reset();
    }

    public static void Reset()
    {
        isInitialized = false;
        allLanguages.Clear();
        enabledLanguages.Clear();
        languagesById.Clear();
        languagesByCode.Clear();
        loggedWarnings.Clear();
        customResourceTextLoader = null;
    }

    /// <summary>
    /// 테스트 하네스용 리소스 로더 주입(null 전달 시 Unity Resources.Load 사용으로 복원).
    /// </summary>
    public static void SetResourceTextLoaderForTests(Func<string, string> loader)
    {
        Reset();
        customResourceTextLoader = loader;
    }

    public static void EnsureInitialized()
    {
        if (isInitialized)
        {
            return;
        }

        TryInitialize(out _);
    }

    public static bool TryInitialize(out string error)
    {
        allLanguages.Clear();
        enabledLanguages.Clear();
        languagesById.Clear();
        languagesByCode.Clear();

        string configText = LoadResourceText(LanguageDefinition.ConfigResourcePath);
        List<LanguageDefinition> parsed;
        bool loaded;

        if (configText == null)
        {
            error = $"[LocalizationManager] Resources/{LanguageDefinition.ConfigResourcePath}.csv 파일을 찾을 수 없습니다.";
            parsed = new List<LanguageDefinition>();
            loaded = false;
        }
        else
        {
            loaded = LanguageDefinition.TryParseCsv(configText, out parsed, out error);
        }

        if (!loaded || parsed == null || parsed.Count == 0)
        {
            Debug.LogError($"{error} 기본 언어({DefaultLanguageCode}, ID={DefaultLanguageId})로 비상 폴백합니다.");
            parsed = new List<LanguageDefinition>
            {
                new LanguageDefinition(DefaultLanguageId, DefaultLanguageCode, "English", "Silver_Latin", true)
            };
        }

        for (int i = 0; i < parsed.Count; i++)
        {
            LanguageDefinition def = parsed[i];
            allLanguages.Add(def);
            languagesById[def.ID] = def;
            languagesByCode[def.Code] = def;
            if (def.Enabled)
            {
                enabledLanguages.Add(def);
            }
        }

        if (enabledLanguages.Count == 0)
        {
            LanguageDefinition fallback = GetFallbackDefinitionInternal();
            enabledLanguages.Add(fallback);
            Debug.LogWarning($"[LocalizationManager] LanguageConfig.csv에 Enabled=1 언어가 없어 '{fallback.Code}'(ID={fallback.ID})를 활성화합니다.");
        }

        isInitialized = true;
        return loaded;
    }

    public static IReadOnlyList<LanguageDefinition> GetAllLanguages()
    {
        EnsureInitialized();
        return allLanguages;
    }

    public static IReadOnlyList<LanguageDefinition> GetEnabledLanguages()
    {
        EnsureInitialized();
        return enabledLanguages;
    }

    public static bool TryGetById(int id, out LanguageDefinition def)
    {
        EnsureInitialized();
        return languagesById.TryGetValue(id, out def);
    }

    public static bool TryGetByCode(string code, out LanguageDefinition def)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(code))
        {
            def = null;
            return false;
        }

        return languagesByCode.TryGetValue(code, out def);
    }

    public static LanguageDefinition GetDefaultLanguage()
    {
        EnsureInitialized();
        return GetFallbackDefinitionInternal();
    }

    /// <summary>
    /// 요청된 언어 ID가 존재하고 Enabled==true이면 해당 언어를 반환하고,
    /// 존재하지 않거나 비활성(Enabled==false)이면 안전한 기본 언어(EN, ID 0)를 반환한다.
    /// </summary>
    public static LanguageDefinition ResolveEffectiveLanguage(int requestedId, out bool fellBackToDefault)
    {
        EnsureInitialized();

        if (languagesById.TryGetValue(requestedId, out LanguageDefinition def) && def.Enabled)
        {
            fellBackToDefault = false;
            return def;
        }

        LanguageDefinition fallback = GetFallbackDefinitionInternal();
        fellBackToDefault = true;

        string reason = def == null
            ? $"존재하지 않는 언어 ID({requestedId})"
            : $"비활성(Enabled=0) 언어 '{def.Code}'(ID={requestedId})";
        LogWarningOnce(
            "FallbackLangId:" + requestedId,
            $"[LocalizationManager] {reason} 요청 → 기본 언어 '{fallback.Code}'(ID={fallback.ID})로 진입합니다.");

        return fallback;
    }

    public static int ResolveEffectiveLanguageId(int requestedId)
    {
        LanguageDefinition resolved = ResolveEffectiveLanguage(requestedId, out _);
        return resolved.ID;
    }

    public static string GetStringTextResourcePath(string languageCode)
    {
        return LocalizationResourceRoot + "/" + languageCode + "/" + StringTextResourceName;
    }

    public static string GetDialogTextResourcePath(string languageCode)
    {
        return LocalizationResourceRoot + "/" + languageCode + "/" + DialogTextResourceName;
    }

    /// <summary>
    /// 언어 변경 단일 경로: 대상 언어 2개 CSV + EN 폴백 CSV를 임시 버퍼에 모두 로드·검증한 뒤
    /// 성공 시에만 target에 원자적으로 적용한다. 실패 시 기존 언어를 유지하고 에러 로그를 출력한다.
    /// </summary>
    public static bool TryChangeLanguage(
        ILocalizationTarget target,
        int requestedLanguageId,
        bool allowDisabledLanguage = false)
    {
        if (target == null)
        {
            Debug.LogError("[LocalizationManager] TryChangeLanguage 대상(target)이 null입니다.");
            return false;
        }

        if (!TryLoadLanguageSnapshot(
                requestedLanguageId,
                out LocalizationTableSnapshot snapshot,
                out string error,
                allowDisabledLanguage))
        {
            Debug.LogError($"[LocalizationManager] 언어 변경 실패(기존 언어 유지): {error}");
            return false;
        }

        target.ApplyLocalizationSnapshot(snapshot);
        return true;
    }

    /// <summary>
    /// 대상 언어 CSV + EN 폴백 CSV를 임시 스냅샷 버퍼로 로드하고 EN 폴백을 병합한다.
    /// </summary>
    public static bool TryLoadLanguageSnapshot(
        int requestedLanguageId,
        out LocalizationTableSnapshot snapshot,
        out string error,
        bool allowDisabledLanguage = false)
    {
        EnsureInitialized();
        snapshot = null;
        error = null;

        LanguageDefinition targetDef;
        if (allowDisabledLanguage)
        {
            if (!languagesById.TryGetValue(requestedLanguageId, out targetDef))
            {
                targetDef = GetFallbackDefinitionInternal();
                LogWarningOnce(
                    "FallbackLangId:" + requestedLanguageId,
                    $"[LocalizationManager] 존재하지 않는 언어 ID({requestedLanguageId}) 요청 → 기본 언어 '{targetDef.Code}'(ID={targetDef.ID})로 진입합니다.");
            }
        }
        else
        {
            targetDef = ResolveEffectiveLanguage(requestedLanguageId, out _);
        }

        LanguageDefinition fallbackDef = GetFallbackDefinitionInternal();

        // 1. EN 폴백 CSV 2종을 임시 버퍼에 먼저 로드
        if (!TryLoadLanguageRawTables(
                fallbackDef.Code,
                out List<RawStringRow> enStringRows,
                out List<RawDialogRow> enDialogRows,
                out error))
        {
            error = $"EN 폴백 언어('{fallbackDef.Code}') CSV 로드 실패: {error}";
            return false;
        }

        // 2. 대상 언어가 EN과 다르면 대상 언어 CSV 2종도 임시 버퍼에 로드
        List<RawStringRow> targetStringRows;
        List<RawDialogRow> targetDialogRows;
        if (string.Equals(targetDef.Code, fallbackDef.Code, StringComparison.OrdinalIgnoreCase))
        {
            targetStringRows = enStringRows;
            targetDialogRows = enDialogRows;
        }
        else
        {
            if (!TryLoadLanguageRawTables(
                    targetDef.Code,
                    out targetStringRows,
                    out targetDialogRows,
                    out error))
            {
                error = $"대상 언어('{targetDef.Code}', ID={targetDef.ID}) CSV 로드 실패: {error}";
                return false;
            }
        }

        // 3. EN 폴백 인덱스 구성
        Dictionary<EStringType, string> enStringByEnum = new Dictionary<EStringType, string>(enStringRows.Count);
        Dictionary<int, string> enStringById = new Dictionary<int, string>(enStringRows.Count);
        for (int i = 0; i < enStringRows.Count; i++)
        {
            RawStringRow row = enStringRows[i];
            if (!string.IsNullOrWhiteSpace(row.Text))
            {
                if (row.HasValidEnum && !enStringByEnum.ContainsKey(row.StringType))
                {
                    enStringByEnum.Add(row.StringType, row.Text);
                }

                if (!enStringById.ContainsKey(row.StringId))
                {
                    enStringById.Add(row.StringId, row.Text);
                }
            }
        }

        Dictionary<int, string> enDialogById = new Dictionary<int, string>(enDialogRows.Count);
        for (int i = 0; i < enDialogRows.Count; i++)
        {
            RawDialogRow row = enDialogRows[i];
            if (!string.IsNullOrWhiteSpace(row.Text) && !enDialogById.ContainsKey(row.DialogId))
            {
                enDialogById.Add(row.DialogId, row.Text);
            }
        }

        // 4. 최종 StringText 버퍼 및 조회 인덱스 구성 (빈 셀 / 누락 행은 EN 폴백 적용)
        List<StringText> finalStrings = new List<StringText>(Math.Max(targetStringRows.Count, enStringRows.Count));
        Dictionary<EStringType, StringText> stringByEnum = new Dictionary<EStringType, StringText>(enStringRows.Count);
        Dictionary<int, StringText> stringById = new Dictionary<int, StringText>(enStringRows.Count);

        for (int i = 0; i < targetStringRows.Count; i++)
        {
            RawStringRow row = targetStringRows[i];
            string resolvedText = ResolveStringCellWithFallback(
                row,
                enStringByEnum,
                enStringById);

            StringText item = new StringText
            {
                stringId = row.StringId,
                stringType = row.HasValidEnum ? row.StringType : default(EStringType),
                stringText = resolvedText
            };

            finalStrings.Add(item);

            if (row.HasValidEnum && !stringByEnum.ContainsKey(row.StringType))
            {
                stringByEnum.Add(row.StringType, item);
            }

            if (!stringById.ContainsKey(row.StringId))
            {
                stringById.Add(row.StringId, item);
            }
        }

        // 대상 언어 CSV에 아예 누락된 행이 EN에 존재하면 보충하여 직접 접근(Parser.strings)도 안전하게 보호
        if (!ReferenceEquals(targetStringRows, enStringRows))
        {
            for (int i = 0; i < enStringRows.Count; i++)
            {
                RawStringRow enRow = enStringRows[i];
                bool existsByEnum = enRow.HasValidEnum && stringByEnum.ContainsKey(enRow.StringType);
                bool existsById = stringById.ContainsKey(enRow.StringId);
                if (existsByEnum || existsById)
                {
                    continue;
                }

                string resolvedText = !string.IsNullOrWhiteSpace(enRow.Text)
                    ? enRow.Text
                    : (!string.IsNullOrEmpty(enRow.RawEnum)
                        ? enRow.RawEnum
                        : enRow.StringId.ToString(CultureInfo.InvariantCulture));

                StringText fallbackItem = new StringText
                {
                    stringId = enRow.StringId,
                    stringType = enRow.HasValidEnum ? enRow.StringType : default(EStringType),
                    stringText = resolvedText
                };

                finalStrings.Add(fallbackItem);
                if (enRow.HasValidEnum && !stringByEnum.ContainsKey(enRow.StringType))
                {
                    stringByEnum.Add(enRow.StringType, fallbackItem);
                }

                if (!stringById.ContainsKey(enRow.StringId))
                {
                    stringById.Add(enRow.StringId, fallbackItem);
                }
            }
        }

        // 5. 최종 DialogText 버퍼 및 조회 인덱스 구성 (빈 셀 / 누락 행은 EN 폴백 적용)
        List<DialogText> finalDialogs = new List<DialogText>(Math.Max(targetDialogRows.Count, enDialogRows.Count));
        Dictionary<int, DialogText> dialogById = new Dictionary<int, DialogText>(enDialogRows.Count);

        for (int i = 0; i < targetDialogRows.Count; i++)
        {
            RawDialogRow row = targetDialogRows[i];
            string resolvedText = ResolveDialogCellWithFallback(row, enDialogById);

            DialogText item = new DialogText
            {
                dialogId = row.DialogId,
                dialogGroupId = row.GroupId,
                characterId = row.CharacterId,
                emotion = row.Emotion,
                dialogTextEN = resolvedText
            };

            finalDialogs.Add(item);
            if (!dialogById.ContainsKey(row.DialogId))
            {
                dialogById.Add(row.DialogId, item);
            }
        }

        // 대상 언어 CSV에 아예 누락된 대사 행이 EN에 존재하면 보충하여 GroupID+순번 보호
        if (!ReferenceEquals(targetDialogRows, enDialogRows))
        {
            for (int i = 0; i < enDialogRows.Count; i++)
            {
                RawDialogRow enRow = enDialogRows[i];
                if (dialogById.ContainsKey(enRow.DialogId))
                {
                    continue;
                }

                string resolvedText = !string.IsNullOrWhiteSpace(enRow.Text)
                    ? enRow.Text
                    : enRow.DialogId.ToString(CultureInfo.InvariantCulture);

                DialogText fallbackItem = new DialogText
                {
                    dialogId = enRow.DialogId,
                    dialogGroupId = enRow.GroupId,
                    characterId = enRow.CharacterId,
                    emotion = enRow.Emotion,
                    dialogTextEN = resolvedText
                };

                finalDialogs.Add(fallbackItem);
                dialogById.Add(enRow.DialogId, fallbackItem);
            }
        }

        // 6. 대상 언어 폰트 스테이징 로드 (파일럿 단계에서 미생성 폰트 에셋은 경고 후 기존 폰트 유지)
        FontManager.EnsureLanguageNamesFontLoaded();
        if (!FontManager.TryLoadFont(targetDef.FontKey, out TMP_FontAsset stagedFont))
        {
            LogWarningOnce(
                "MissingStageFont:" + targetDef.FontKey,
                $"[LocalizationManager] 폰트 에셋 'Resources/{FontManager.GetFontResourcePath(targetDef.FontKey)}.asset'을(를) 찾지 못했습니다 " +
                $"(언어='{targetDef.Code}'). 기존 폰트를 유지한 채 텍스트만 전환합니다.");
        }

        snapshot = new LocalizationTableSnapshot
        {
            Language = targetDef,
            FallbackLanguage = fallbackDef,
            FontAsset = stagedFont,
            Strings = finalStrings,
            Dialogs = finalDialogs,
            StringByEnum = stringByEnum,
            StringById = stringById,
            DialogById = dialogById,
            FallbackStringByEnum = enStringByEnum,
            FallbackStringById = enStringById,
            FallbackDialogById = enDialogById
        };

        return true;
    }

    private static bool TryLoadLanguageRawTables(
        string languageCode,
        out List<RawStringRow> stringRows,
        out List<RawDialogRow> dialogRows,
        out string error)
    {
        stringRows = null;
        dialogRows = null;
        error = null;

        string stringPath = GetStringTextResourcePath(languageCode);
        string stringCsv = LoadResourceText(stringPath);
        if (stringCsv == null)
        {
            error = $"Resources/{stringPath}.csv 파일을 찾을 수 없습니다.";
            return false;
        }

        if (!TryParseStringTextCsv(stringCsv, stringPath, out stringRows, out error))
        {
            return false;
        }

        string dialogPath = GetDialogTextResourcePath(languageCode);
        string dialogCsv = LoadResourceText(dialogPath);
        if (dialogCsv == null)
        {
            error = $"Resources/{dialogPath}.csv 파일을 찾을 수 없습니다.";
            return false;
        }

        if (!TryParseDialogTextCsv(dialogCsv, dialogPath, out dialogRows, out error))
        {
            return false;
        }

        return true;
    }

    private static bool TryParseStringTextCsv(
        string csvText,
        string sourceLabel,
        out List<RawStringRow> rows,
        out string error)
    {
        rows = new List<RawStringRow>();
        error = null;

        if (!LanguageDefinition.TrySplitPipeCsvLines(csvText, out List<string> lines, out error))
        {
            error = $"[{sourceLabel}] {error}";
            return false;
        }

        string[] headers = LanguageDefinition.SplitHeaderLine(lines[0], out Dictionary<string, int> headerIndices, out string headerError);
        if (headers == null)
        {
            error = $"[{sourceLabel}] 헤더 오류: {headerError}";
            return false;
        }

        if (!LanguageDefinition.TryGetRequiredColumn(headerIndices, "Index", out int indexCol, out error) ||
            !LanguageDefinition.TryGetRequiredColumn(headerIndices, "Enum", out int enumCol, out error) ||
            !LanguageDefinition.TryGetRequiredColumn(headerIndices, "Text", out int textCol, out error))
        {
            error = $"[{sourceLabel}] {error}";
            return false;
        }

        for (int i = 1; i < lines.Count; i++)
        {
            int lineNumber = i + 1;
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] cells = line.Split('|');
            if (cells.Length != headers.Length)
            {
                error = $"[{sourceLabel}:L{lineNumber}] 열 개수 불일치 (기대: {headers.Length}, 실제: {cells.Length})";
                rows.Clear();
                return false;
            }

            string idRaw = cells[indexCol].Trim();
            string enumRaw = cells[enumCol].Trim();
            string textVal = cells[textCol];

            if (!int.TryParse(idRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int stringId))
            {
                error = $"[{sourceLabel}:L{lineNumber}] 유효하지 않은 Index '{idRaw}'";
                rows.Clear();
                return false;
            }

            bool hasValidEnum = false;
            EStringType parsedEnum = default(EStringType);
            if (!string.IsNullOrEmpty(enumRaw) &&
                Enum.TryParse<EStringType>(enumRaw, ignoreCase: false, out parsedEnum) &&
                Enum.IsDefined(typeof(EStringType), parsedEnum))
            {
                hasValidEnum = true;
            }
            else if (!string.IsNullOrEmpty(enumRaw))
            {
                LogWarningOnce(
                    "UnknownCsvEnum:" + enumRaw,
                    $"[LocalizationManager] [{sourceLabel}:L{lineNumber}] EStringType에 정의되지 않은 Enum 키 '{enumRaw}'");
            }

            rows.Add(new RawStringRow
            {
                StringId = stringId,
                RawEnum = enumRaw,
                HasValidEnum = hasValidEnum,
                StringType = parsedEnum,
                Text = textVal
            });
        }

        return true;
    }

    private static bool TryParseDialogTextCsv(
        string csvText,
        string sourceLabel,
        out List<RawDialogRow> rows,
        out string error)
    {
        rows = new List<RawDialogRow>();
        error = null;

        if (!LanguageDefinition.TrySplitPipeCsvLines(csvText, out List<string> lines, out error))
        {
            error = $"[{sourceLabel}] {error}";
            return false;
        }

        string[] headers = LanguageDefinition.SplitHeaderLine(lines[0], out Dictionary<string, int> headerIndices, out string headerError);
        if (headers == null)
        {
            error = $"[{sourceLabel}] 헤더 오류: {headerError}";
            return false;
        }

        if (!LanguageDefinition.TryGetRequiredColumn(headerIndices, "Index", out int indexCol, out error) ||
            !LanguageDefinition.TryGetRequiredColumn(headerIndices, "GroupID", out int groupCol, out error) ||
            !LanguageDefinition.TryGetRequiredColumn(headerIndices, "CharacterID", out int charCol, out error) ||
            !LanguageDefinition.TryGetRequiredColumn(headerIndices, "Emotion", out int emotionCol, out error) ||
            !LanguageDefinition.TryGetRequiredColumn(headerIndices, "Text", out int textCol, out error))
        {
            error = $"[{sourceLabel}] {error}";
            return false;
        }

        for (int i = 1; i < lines.Count; i++)
        {
            int lineNumber = i + 1;
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] cells = line.Split('|');
            if (cells.Length != headers.Length)
            {
                error = $"[{sourceLabel}:L{lineNumber}] 열 개수 불일치 (기대: {headers.Length}, 실제: {cells.Length})";
                rows.Clear();
                return false;
            }

            string idRaw = cells[indexCol].Trim();
            string groupRaw = cells[groupCol].Trim();
            string charRaw = cells[charCol].Trim();
            string emotionRaw = cells[emotionCol].Trim();
            string textVal = cells[textCol];

            if (!int.TryParse(idRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dialogId))
            {
                error = $"[{sourceLabel}:L{lineNumber}] 유효하지 않은 Index '{idRaw}'";
                rows.Clear();
                return false;
            }

            if (!int.TryParse(groupRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int groupId))
            {
                error = $"[{sourceLabel}:L{lineNumber}] 유효하지 않은 GroupID '{groupRaw}'";
                rows.Clear();
                return false;
            }

            if (!int.TryParse(charRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int characterId))
            {
                error = $"[{sourceLabel}:L{lineNumber}] 유효하지 않은 CharacterID '{charRaw}'";
                rows.Clear();
                return false;
            }

            EEmotionType emotion = EEmotionType.normal;
            if (!string.IsNullOrEmpty(emotionRaw) &&
                Enum.TryParse<EEmotionType>(emotionRaw, ignoreCase: true, out EEmotionType parsedEmotion) &&
                Enum.IsDefined(typeof(EEmotionType), parsedEmotion))
            {
                emotion = parsedEmotion;
            }

            rows.Add(new RawDialogRow
            {
                DialogId = dialogId,
                GroupId = groupId,
                CharacterId = characterId,
                Emotion = emotion,
                Text = textVal
            });
        }

        return true;
    }

    private static string ResolveStringCellWithFallback(
        RawStringRow row,
        Dictionary<EStringType, string> enStringByEnum,
        Dictionary<int, string> enStringById)
    {
        if (!string.IsNullOrWhiteSpace(row.Text))
        {
            return row.Text;
        }

        if (row.HasValidEnum &&
            enStringByEnum.TryGetValue(row.StringType, out string enByEnum) &&
            !string.IsNullOrWhiteSpace(enByEnum))
        {
            return enByEnum;
        }

        if (enStringById.TryGetValue(row.StringId, out string enById) &&
            !string.IsNullOrWhiteSpace(enById))
        {
            return enById;
        }

        string fallbackKey = !string.IsNullOrEmpty(row.RawEnum)
            ? row.RawEnum
            : row.StringId.ToString(CultureInfo.InvariantCulture);

        LogWarningOnce(
            "EmptyStringBoth:" + fallbackKey,
            $"[LocalizationManager] StringText 키 '{fallbackKey}'가 현재 언어와 EN 모두 비어 있어 키 문자열을 반환합니다.");
        return fallbackKey;
    }

    private static string ResolveDialogCellWithFallback(
        RawDialogRow row,
        Dictionary<int, string> enDialogById)
    {
        if (!string.IsNullOrWhiteSpace(row.Text))
        {
            return row.Text;
        }

        if (enDialogById.TryGetValue(row.DialogId, out string enText) &&
            !string.IsNullOrWhiteSpace(enText))
        {
            return enText;
        }

        string idKey = row.DialogId.ToString(CultureInfo.InvariantCulture);
        LogWarningOnce(
            "EmptyDialogBoth:" + idKey,
            $"[LocalizationManager] DialogText ID '{idKey}'가 현재 언어와 EN 모두 비어 있어 대사 ID를 반환합니다.");
        return idKey;
    }

    private static LanguageDefinition GetFallbackDefinitionInternal()
    {
        if (languagesById.TryGetValue(DefaultLanguageId, out LanguageDefinition byId))
        {
            return byId;
        }

        if (languagesByCode.TryGetValue(DefaultLanguageCode, out LanguageDefinition byCode))
        {
            return byCode;
        }

        if (enabledLanguages.Count > 0)
        {
            return enabledLanguages[0];
        }

        if (allLanguages.Count > 0)
        {
            return allLanguages[0];
        }

        return new LanguageDefinition(DefaultLanguageId, DefaultLanguageCode, "English", "Silver_Latin", true);
    }

    private static string LoadResourceText(string resourcePath)
    {
        if (customResourceTextLoader != null)
        {
            return customResourceTextLoader(resourcePath);
        }

        TextAsset asset = Resources.Load<TextAsset>(resourcePath);
        return asset != null ? asset.text : null;
    }

    private static void LogWarningOnce(string deduplicationKey, string message)
    {
        if (loggedWarnings.Add(deduplicationKey))
        {
            Debug.LogWarning(message);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Assets/Resources/BibleAbility.csv 로더 및 검증기.
/// 전역 싱글턴 없이 Parser에서 기본 마법 사전 구축 후 호출한다.
/// </summary>
public static class BibleAbilityLoader
{
    public const string ResourceName = "BibleAbility";
    public const string DefaultSourceName = "Assets/Resources/BibleAbility.csv";
    public const int ExpectedColumnCount = 5;
    public const int UnlockLevelFirst = 5;
    public const int UnlockLevelSecond = 10;

    public static readonly string[] ExpectedHeaders =
    {
        "MagicId",
        "UnlockLevel",
        "EffectKey",
        "Value",
        "DescriptionKey"
    };

    private struct IndexedLine
    {
        public int LineNumber;
        public string Text;
    }

    public static BibleAbilityLoadResult LoadFromResources(
        IReadOnlyDictionary<int, Item> itemDict,
        IReadOnlyDictionary<(int, int), Magic> magicsDict,
        BibleAbilityRuleCatalog ruleCatalog = null)
    {
        TextAsset csvAsset = Resources.Load<TextAsset>(ResourceName);
        string csvText = csvAsset != null ? csvAsset.text : null;
        return Parse(csvText, DefaultSourceName, itemDict, magicsDict, ruleCatalog);
    }

    public static BibleAbilityLoadResult Parse(
        string csvText,
        string sourceName,
        IReadOnlyDictionary<int, Item> itemDict,
        IReadOnlyDictionary<(int, int), Magic> magicsDict,
        BibleAbilityRuleCatalog ruleCatalog = null)
    {
        string fileLabel = string.IsNullOrWhiteSpace(sourceName) ? DefaultSourceName : sourceName;
        BibleAbilityRuleCatalog catalog = ruleCatalog ?? BibleAbilityRuleCatalog.Default;

        var tempDict = new Dictionary<(int magicId, int unlockLevel), BibleAbilityDefinition>();
        var diagnostics = new List<BibleAbilityDiagnostic>();

        if (csvText == null)
        {
            diagnostics.Add(new BibleAbilityDiagnostic(
                BibleAbilityDiagnosticSeverity.Error,
                BibleAbilityDiagnosticCode.MissingFile,
                fileLabel,
                0,
                0,
                0,
                $"Resources/{ResourceName}.csv 파일을 찾을 수 없습니다."));
            return new BibleAbilityLoadResult(tempDict, diagnostics, hasFileOrHeaderError: true);
        }

        string normalized = StripUtf8Bom(csvText);
        List<IndexedLine> lines = SplitLinesWithNumbers(normalized);

        int headerIndex = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(lines[i].Text))
            {
                headerIndex = i;
                break;
            }
        }

        if (headerIndex < 0)
        {
            diagnostics.Add(new BibleAbilityDiagnostic(
                BibleAbilityDiagnosticSeverity.Error,
                BibleAbilityDiagnosticCode.InvalidHeader,
                fileLabel,
                1,
                0,
                0,
                "CSV 헤더가 비어 있습니다."));
            return new BibleAbilityLoadResult(tempDict, diagnostics, hasFileOrHeaderError: true);
        }

        IndexedLine headerLine = lines[headerIndex];
        if (!ValidateHeader(headerLine.Text, out string headerError))
        {
            diagnostics.Add(new BibleAbilityDiagnostic(
                BibleAbilityDiagnosticSeverity.Error,
                BibleAbilityDiagnosticCode.InvalidHeader,
                fileLabel,
                headerLine.LineNumber,
                0,
                0,
                headerError));
            return new BibleAbilityLoadResult(tempDict, diagnostics, hasFileOrHeaderError: true);
        }

        var keyLineNumbers = new Dictionary<(int magicId, int unlockLevel), List<int>>();
        var validCandidates = new List<BibleAbilityDefinition>();

        for (int i = headerIndex + 1; i < lines.Count; i++)
        {
            IndexedLine entry = lines[i];
            if (string.IsNullOrWhiteSpace(entry.Text))
            {
                continue;
            }

            string[] cols = entry.Text.Split(',');
            if (cols.Length != ExpectedColumnCount)
            {
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidColumnCount,
                    fileLabel,
                    entry.LineNumber,
                    0,
                    0,
                    $"열 개수가 올바르지 않습니다 (기대: {ExpectedColumnCount}, 실제: {cols.Length})."));
                continue;
            }

            string magicIdRaw = cols[0].Trim();
            string unlockLevelRaw = cols[1].Trim();
            string effectKeyRaw = cols[2].Trim();
            string valueRaw = cols[3].Trim();
            string descriptionKeyRaw = cols[4].Trim();

            bool rowValid = true;
            int magicId = 0;
            int unlockLevel = 0;
            bool magicIdParsedPositive = false;
            bool unlockLevelParsedValid = false;
            Item item = null;
            Magic magic = null;
            BibleAbilityEffectRule rule = null;
            float parsedValue = 0f;

            // 1. MagicId 검증
            if (!int.TryParse(magicIdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedId) ||
                parsedId <= 0)
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidMagicId,
                    fileLabel,
                    entry.LineNumber,
                    0,
                    0,
                    $"MagicId는 양의 정수여야 합니다 (실제: '{magicIdRaw}')."));
            }
            else
            {
                magicId = parsedId;
                magicIdParsedPositive = true;
            }

            // 2. UnlockLevel 검증 (5 또는 10)
            if (!int.TryParse(unlockLevelRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedLevel))
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidUnlockLevel,
                    fileLabel,
                    entry.LineNumber,
                    magicId,
                    0,
                    $"UnlockLevel은 5 또는 10이어야 합니다 (실제: '{unlockLevelRaw}')."));
            }
            else
            {
                unlockLevel = parsedLevel;
                if (unlockLevel != UnlockLevelFirst && unlockLevel != UnlockLevelSecond)
                {
                    rowValid = false;
                    diagnostics.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.InvalidUnlockLevel,
                        fileLabel,
                        entry.LineNumber,
                        magicId,
                        unlockLevel,
                        $"UnlockLevel은 5 또는 10이어야 합니다 (실제: {unlockLevel})."));
                }
                else
                {
                    unlockLevelParsedValid = true;
                }
            }

            // (MagicId, UnlockLevel) 중복 출현 추적
            if (magicIdParsedPositive && unlockLevelParsedValid)
            {
                var key = (magicId, unlockLevel);
                if (!keyLineNumbers.TryGetValue(key, out List<int> occurrences))
                {
                    occurrences = new List<int>();
                    keyLineNumbers.Add(key, occurrences);
                }
                occurrences.Add(entry.LineNumber);
            }

            // 3. item.csv 존재 및 bible 타입 검증
            if (magicIdParsedPositive)
            {
                if (itemDict == null || !itemDict.TryGetValue(magicId, out item) || item == null)
                {
                    rowValid = false;
                    diagnostics.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.UnknownMagicId,
                        fileLabel,
                        entry.LineNumber,
                        magicId,
                        unlockLevel,
                        $"item.csv에 존재하지 않는 MagicId입니다 ({magicId})."));
                }
                else if (item.itemType != EItemType.bible)
                {
                    rowValid = false;
                    diagnostics.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.NotBibleItem,
                        fileLabel,
                        entry.LineNumber,
                        magicId,
                        unlockLevel,
                        $"item.csv에서 MagicId {magicId}의 타입이 bible이 아닙니다 (실제: {item.itemType})."));
                }
            }

            // 4. Magic.csv에 해당 레벨 레코드 존재 검증
            if (magicIdParsedPositive && unlockLevelParsedValid && item != null && item.itemType == EItemType.bible)
            {
                if (magicsDict == null || !magicsDict.TryGetValue((magicId, unlockLevel), out magic) || magic == null)
                {
                    rowValid = false;
                    diagnostics.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.MissingMagicLevel,
                        fileLabel,
                        entry.LineNumber,
                        magicId,
                        unlockLevel,
                        $"Magic.csv에 (MagicId={magicId}, Level={unlockLevel}) 레코드가 없습니다."));
                }
            }

            // 5. EffectKey 검증 (대소문자 구분, 숫자 문자열·미등록 이름·빈 값 거부)
            if (string.IsNullOrEmpty(effectKeyRaw))
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidEffectKey,
                    fileLabel,
                    entry.LineNumber,
                    magicId,
                    unlockLevel,
                    "EffectKey가 비어 있습니다."));
            }
            else if (IsNumericString(effectKeyRaw))
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidEffectKey,
                    fileLabel,
                    entry.LineNumber,
                    magicId,
                    unlockLevel,
                    $"EffectKey에 숫자 문자열은 허용되지 않습니다 ('{effectKeyRaw}')."));
            }
            else if (!catalog.TryGetRule(effectKeyRaw, out rule))
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidEffectKey,
                    fileLabel,
                    entry.LineNumber,
                    magicId,
                    unlockLevel,
                    $"등록되지 않았거나 대소문자가 일치하지 않는 EffectKey입니다 ('{effectKeyRaw}')."));
            }
            else if (magic != null && !rule.IsAllowedFor(magic.magicType))
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.IncompatibleMagicType,
                    fileLabel,
                    entry.LineNumber,
                    magicId,
                    unlockLevel,
                    $"EffectKey '{effectKeyRaw}'은(는) 바이블 타입 '{magic.magicType}'에 사용할 수 없습니다."));
            }

            // 6. Value 검증 (InvariantCulture, 유한한 수, 단위별 정수 및 범위 검사)
            if (string.IsNullOrEmpty(valueRaw) ||
                !double.TryParse(valueRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble) ||
                double.IsNaN(parsedDouble) ||
                double.IsInfinity(parsedDouble))
            {
                rowValid = false;
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.InvalidValue,
                    fileLabel,
                    entry.LineNumber,
                    magicId,
                    unlockLevel,
                    $"Value는 유한한 실수여야 합니다 (실제: '{valueRaw}')."));
            }
            else
            {
                parsedValue = (float)parsedDouble;
                if (float.IsNaN(parsedValue) || float.IsInfinity(parsedValue))
                {
                    rowValid = false;
                    diagnostics.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.InvalidValue,
                        fileLabel,
                        entry.LineNumber,
                        magicId,
                        unlockLevel,
                        $"Value가 유효한 float 범위를 벗어났습니다 (실제: '{valueRaw}')."));
                }
                else if (rule != null)
                {
                    if (rule.RequiresInteger && Math.Abs(parsedDouble - Math.Truncate(parsedDouble)) > 0.0)
                    {
                        rowValid = false;
                        diagnostics.Add(new BibleAbilityDiagnostic(
                            BibleAbilityDiagnosticSeverity.Error,
                            BibleAbilityDiagnosticCode.NonIntegerValue,
                            fileLabel,
                            entry.LineNumber,
                            magicId,
                            unlockLevel,
                            $"EffectKey '{rule.KeyName}'({rule.Unit})의 Value는 정수여야 합니다 (실제: '{valueRaw}')."));
                    }
                    else if (parsedValue < rule.MinValue || parsedValue > rule.MaxValue)
                    {
                        rowValid = false;
                        diagnostics.Add(new BibleAbilityDiagnostic(
                            BibleAbilityDiagnosticSeverity.Error,
                            BibleAbilityDiagnosticCode.ValueOutOfRange,
                            fileLabel,
                            entry.LineNumber,
                            magicId,
                            unlockLevel,
                            string.Format(
                                CultureInfo.InvariantCulture,
                                "EffectKey '{0}'({1})의 Value가 허용 범위 [{2}, {3}]를 벗어났습니다 (실제: {4}).",
                                rule.KeyName,
                                rule.Unit,
                                rule.MinValue,
                                rule.MaxValue,
                                valueRaw)));
                    }
                }
            }

            if (rowValid)
            {
                validCandidates.Add(new BibleAbilityDefinition(
                    magicId,
                    unlockLevel,
                    rule.EffectKey,
                    parsedValue,
                    descriptionKeyRaw,
                    entry.LineNumber));
            }
        }

        // 중복 키는 해당 키의 모든 행을 무효화하고 다른 바이블의 정상 행은 유지한다.
        var duplicateKeys = new HashSet<(int magicId, int unlockLevel)>();
        foreach (KeyValuePair<(int magicId, int unlockLevel), List<int>> kv in keyLineNumbers)
        {
            if (kv.Value.Count <= 1)
            {
                continue;
            }

            duplicateKeys.Add(kv.Key);
            string lineSummary = FormatLineList(kv.Value);
            for (int i = 0; i < kv.Value.Count; i++)
            {
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    BibleAbilityDiagnosticCode.DuplicateKey,
                    fileLabel,
                    kv.Value[i],
                    kv.Key.magicId,
                    kv.Key.unlockLevel,
                    $"중복 키 (MagicId={kv.Key.magicId}, UnlockLevel={kv.Key.unlockLevel})가 발견되어 해당 키의 모든 행({lineSummary})을 무효화합니다."));
            }
        }

        // 유효 후보 중 중복 키가 아닌 행만 임시 사전에 반영하고, DescriptionKey 경고를 별도 진단한다.
        var seenDescriptionKeys = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < validCandidates.Count; i++)
        {
            BibleAbilityDefinition def = validCandidates[i];
            var key = (def.MagicId, def.UnlockLevel);
            if (duplicateKeys.Contains(key))
            {
                continue;
            }

            tempDict.Add(key, def);

            if (string.IsNullOrEmpty(def.DescriptionKey))
            {
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Warning,
                    BibleAbilityDiagnosticCode.MissingDescriptionKey,
                    fileLabel,
                    def.SourceLineNumber,
                    def.MagicId,
                    def.UnlockLevel,
                    "DescriptionKey가 비어 있습니다. 런타임 게임 효과는 유지되지만 에디터 검증에서 실패합니다."));
            }
            else if (seenDescriptionKeys.TryGetValue(def.DescriptionKey, out int firstLine))
            {
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Warning,
                    BibleAbilityDiagnosticCode.DuplicateDescriptionKey,
                    fileLabel,
                    def.SourceLineNumber,
                    def.MagicId,
                    def.UnlockLevel,
                    $"중복된 DescriptionKey '{def.DescriptionKey}' (최초 출현: L{firstLine})."));
            }
            else
            {
                seenDescriptionKeys.Add(def.DescriptionKey, def.SourceLineNumber);
            }
        }

        return new BibleAbilityLoadResult(tempDict, diagnostics, hasFileOrHeaderError: false);
    }

    /// <summary>
    /// 언어 데이터 로드 이후 DescriptionKey의 현지화 존재 여부를 별도 검사한다.
    /// 누락 설명은 진단만 반환하며 게임 효과를 제거하지 않는다.
    /// </summary>
    public static List<BibleAbilityDiagnostic> ValidateLoadedDescriptions(
        IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities,
        Func<string, bool> hasLocalizedDescription,
        string sourceName = DefaultSourceName)
    {
        var diagnostics = new List<BibleAbilityDiagnostic>();
        if (abilities == null || abilities.Count == 0 || hasLocalizedDescription == null)
        {
            return diagnostics;
        }

        string fileLabel = string.IsNullOrWhiteSpace(sourceName) ? DefaultSourceName : sourceName;
        foreach (BibleAbilityDefinition def in abilities.Values)
        {
            if (def == null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(def.DescriptionKey))
            {
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Warning,
                    BibleAbilityDiagnosticCode.MissingLocalizedDescription,
                    fileLabel,
                    def.SourceLineNumber,
                    def.MagicId,
                    def.UnlockLevel,
                    "DescriptionKey가 비어 있어 현지화 설명을 조회할 수 없습니다."));
                continue;
            }

            if (!hasLocalizedDescription(def.DescriptionKey))
            {
                diagnostics.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Warning,
                    BibleAbilityDiagnosticCode.MissingLocalizedDescription,
                    fileLabel,
                    def.SourceLineNumber,
                    def.MagicId,
                    def.UnlockLevel,
                    $"현지화 테이블에서 DescriptionKey '{def.DescriptionKey}'를 찾을 수 없습니다."));
            }
        }

        return diagnostics;
    }

    private static bool ValidateHeader(string headerLine, out string error)
    {
        string[] cols = headerLine.Split(',');
        if (cols.Length != ExpectedColumnCount)
        {
            error = $"헤더 열 개수가 올바르지 않습니다 (기대: '{string.Join(",", ExpectedHeaders)}', 실제: '{headerLine}').";
            return false;
        }

        for (int i = 0; i < ExpectedColumnCount; i++)
        {
            string actual = cols[i].Trim();
            if (!string.Equals(actual, ExpectedHeaders[i], StringComparison.Ordinal))
            {
                error = $"헤더가 일치하지 않습니다 (기대: '{string.Join(",", ExpectedHeaders)}', 실제: '{headerLine}').";
                return false;
            }
        }

        error = null;
        return true;
    }

    private static string StripUtf8Bom(string text)
    {
        if (!string.IsNullOrEmpty(text) && text[0] == '\uFEFF')
        {
            return text.Substring(1);
        }

        return text;
    }

    private static List<IndexedLine> SplitLinesWithNumbers(string text)
    {
        var result = new List<IndexedLine>();
        if (string.IsNullOrEmpty(text))
        {
            return result;
        }

        int lineNumber = 1;
        int start = 0;
        int length = text.Length;

        for (int i = 0; i < length; i++)
        {
            char c = text[i];
            if (c == '\r' || c == '\n')
            {
                result.Add(new IndexedLine
                {
                    LineNumber = lineNumber,
                    Text = text.Substring(start, i - start)
                });

                if (c == '\r' && i + 1 < length && text[i + 1] == '\n')
                {
                    i++;
                }

                lineNumber++;
                start = i + 1;
            }
        }

        if (start <= length && start < length)
        {
            result.Add(new IndexedLine
            {
                LineNumber = lineNumber,
                Text = text.Substring(start)
            });
        }

        return result;
    }

    private static bool IsNumericString(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        return double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _);
    }

    private static string FormatLineList(List<int> lineNumbers)
    {
        string[] parts = new string[lineNumbers.Count];
        for (int i = 0; i < lineNumbers.Count; i++)
        {
            parts[i] = "L" + lineNumbers[i].ToString(CultureInfo.InvariantCulture);
        }

        return string.Join(", ", parts);
    }
}

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;
using UnityEngine.InputSystem;

public static class InputGlyphAuditTool
{
    private const string ActionMapsAssetPath = "Assets/Resources/InputActions/ActionMaps.inputactions";
    private const string FontImageAssetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset";
    private const string StringTextCsvAssetPath = "Assets/Localization/Source/StringText.csv";

    private static readonly Regex ResidualKeySpriteRegex = new Regex(
        @"<sprite\s+name\s*=\s*""(?:key_|pad_)[^""]*""\s*/?>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> NavigationTargetActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "UI/Confirm",
        "UI/Cancle",
        "UI/Navigate",
        "Map/Navigate",
        "Map/ZoomIn",
        "Map/ZoomOut",
        "Map/Cancle",
        "ChapelSelection/Navigate",
        "ChapelSelection/Confirm",
        "ChapelSelection/Cancle",
    };

    private static readonly HashSet<string> SkippedAliasAuditKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "keyboard/digit0",
        "keyboard/digit1",
        "keyboard/digit2",
        "keyboard/digit3",
        "keyboard/digit4",
        "keyboard/digit5",
        "keyboard/digit6",
        "keyboard/digit7",
        "keyboard/digit8",
        "keyboard/digit9",
        "keyboard/numpadenter",
    };

    private sealed class AuditRecord
    {
        public string NormalizedPath;
        public string[] ExpectedCandidates;
        public string MatchedSpriteName;
        public bool IsInActionMaps;
        public bool IsInNavigationTargets;
        public bool IsInCsvTokens;
        public readonly SortedSet<string> SourceActions = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        public readonly SortedSet<string> CsvSources = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class CsvAuditResult
    {
        public bool CsvLoaded;
        public int TotalTokenOccurrences;
        public readonly SortedSet<string> UniqueTokens = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> InvalidTokenMessages = new List<string>();
        public readonly List<string> ResidualSpriteMessages = new List<string>();
    }

    [NCCommand("input.audit", "Input", "입력 글리프 감사", NCTab.Routine, NCAction.Check,
        "ActionMaps와 TMP 스프라이트, 원본 CSV에 쓰인 입력 기호를 대조합니다.", 30, Legacy = "Tools/Night Castle/Audit Input Glyphs")]
    public static void RunAudit()
    {
        InputActionAsset actionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionMapsAssetPath);
        if (actionAsset == null)
        {
            Debug.LogError($"[InputGlyphAudit] ActionMaps asset not found at '{ActionMapsAssetPath}'.");
            return;
        }

        TMP_SpriteAsset spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(FontImageAssetPath);
        if (spriteAsset == null)
        {
            spriteAsset = TMP_Settings.defaultSpriteAsset;
        }

        if (spriteAsset == null)
        {
            Debug.LogError($"[InputGlyphAudit] TMP_SpriteAsset not found at '{FontImageAssetPath}' and TMP_Settings.defaultSpriteAsset is null.");
            return;
        }

        HashSet<string> registeredSprites = CollectRegisteredSprites(spriteAsset, out List<string> registeredOrdered);
        Dictionary<string, AuditRecord> records = new Dictionary<string, AuditRecord>(StringComparer.OrdinalIgnoreCase);

        // 1. Collect all bindings from ActionMaps.inputactions
        CollectActionMapBindings(actionAsset, records);

        // 2. Audit StringText.csv tokens & residual hardcoded key/pad <sprite> tags
        CsvAuditResult csvAudit = AuditStringTextCsv(actionAsset, records);

        // 3. Collect all supported rebindable keys from InputGlyphManager's mapping table
        foreach (var kvp in InputGlyphManager.SpriteMappingTable)
        {
            if (SkippedAliasAuditKeys.Contains(kvp.Key))
            {
                continue;
            }

            AuditRecord rec = GetOrCreateRecord(records, kvp.Key);
            if (rec.ExpectedCandidates == null)
            {
                rec.ExpectedCandidates = kvp.Value;
            }
        }

        // 4. Classify into 3 categories
        List<AuditRecord> matched = new List<AuditRecord>();
        List<AuditRecord> missing = new List<AuditRecord>();
        List<AuditRecord> unmapped = new List<AuditRecord>();

        foreach (AuditRecord rec in records.Values.OrderBy(r => r.NormalizedPath, StringComparer.OrdinalIgnoreCase))
        {
            if (rec.ExpectedCandidates == null || rec.ExpectedCandidates.Length == 0)
            {
                unmapped.Add(rec);
                continue;
            }

            string foundSprite = null;
            for (int i = 0; i < rec.ExpectedCandidates.Length; i++)
            {
                if (registeredSprites.Contains(rec.ExpectedCandidates[i]))
                {
                    foundSprite = rec.ExpectedCandidates[i];
                    break;
                }
            }

            if (foundSprite != null)
            {
                rec.MatchedSpriteName = foundSprite;
                matched.Add(rec);
            }
            else
            {
                missing.Add(rec);
            }
        }

        List<AuditRecord> missingNav = missing.Where(r => r.IsInNavigationTargets).ToList();
        List<AuditRecord> missingCsv = missing.Where(r => r.IsInCsvTokens).ToList();
        List<AuditRecord> missingOtherActionMaps = missing.Where(r => r.IsInActionMaps && !r.IsInNavigationTargets && !r.IsInCsvTokens).ToList();
        List<AuditRecord> missingRebindOnly = missing.Where(r => !r.IsInActionMaps && !r.IsInCsvTokens).ToList();

        // 5. Build readable report
        StringBuilder sb = new StringBuilder(6144);
        sb.AppendLine("============================================================");
        sb.AppendLine("[Night Castle] Input Glyph Audit Report (Stage 1 + Stage 2 CSV)");
        sb.AppendLine($"ActionMaps : {ActionMapsAssetPath}");
        sb.AppendLine($"SpriteAsset: {AssetDatabase.GetAssetPath(spriteAsset)} (Registered: {registeredOrdered.Count})");
        sb.AppendLine($"StringText : {StringTextCsvAssetPath} (Loaded: {csvAudit.CsvLoaded}, Tokens: {csvAudit.TotalTokenOccurrences}, Unique: {csvAudit.UniqueTokens.Count})");
        sb.AppendLine($"Summary    : Matched={matched.Count} | Missing={missing.Count} (Nav={missingNav.Count}, CsvTokens={missingCsv.Count}, OtherActions={missingOtherActionMaps.Count}, Rebindable={missingRebindOnly.Count}) | Unmapped={unmapped.Count} | InvalidCsvTokens={csvAudit.InvalidTokenMessages.Count} | ResidualCsvSprites={csvAudit.ResidualSpriteMessages.Count}");
        sb.AppendLine("============================================================");

        // Category 1: Matched
        sb.AppendLine();
        sb.AppendLine($"[1. 정상 매칭] ({matched.Count}건)");
        for (int i = 0; i < matched.Count; i++)
        {
            AuditRecord rec = matched[i];
            string note = BuildAliasNote(rec);
            string sources = BuildSourceSummary(rec);
            sb.AppendLine($"  - {rec.NormalizedPath} -> {rec.MatchedSpriteName}{note}{sources}");
        }

        // Category 2: Missing Sprites (Action Needed)
        sb.AppendLine();
        sb.AppendLine($"[2. 누락된 스프라이트 (작업 필요)] ({missing.Count}건)");

        sb.AppendLine($"  -- (2-A) 네비게이션 대상 액션 기본 바인딩 누락 ({missingNav.Count}건) --");
        if (missingNav.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingNav.Count; i++)
            {
                AuditRecord rec = missingNav[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath}, actions: {string.Join(", ", rec.SourceActions)})");
            }
        }

        sb.AppendLine($"  -- (2-B) StringText.csv 본문 토큰 신규 필요 그리프 누락 ({missingCsv.Count}건) --");
        if (missingCsv.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingCsv.Count; i++)
            {
                AuditRecord rec = missingCsv[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath}, csv: {string.Join(", ", rec.CsvSources)})");
            }
        }

        sb.AppendLine($"  -- (2-C) 기타 ActionMaps 기본 바인딩 누락 ({missingOtherActionMaps.Count}건) --");
        if (missingOtherActionMaps.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingOtherActionMaps.Count; i++)
            {
                AuditRecord rec = missingOtherActionMaps[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath}, actions: {string.Join(", ", rec.SourceActions)})");
            }
        }

        sb.AppendLine($"  -- (2-D) 리바인딩 허용 키 누락 ({missingRebindOnly.Count}건) --");
        if (missingRebindOnly.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingRebindOnly.Count; i++)
            {
                AuditRecord rec = missingRebindOnly[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath})");
            }
        }

        if (missing.Count > 0)
        {
            List<string> uniqueMissingNames = missing
                .Select(r => r.ExpectedCandidates[0])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            sb.AppendLine($"  -- font_image.asset 추가 필요 이름 요약 ({uniqueMissingNames.Count}개) --");
            sb.AppendLine("    " + string.Join(", ", uniqueMissingNames));
        }

        // Category 3: Unmapped Paths
        sb.AppendLine();
        sb.AppendLine($"[3. 매핑 테이블 미등록 경로] ({unmapped.Count}건)");
        if (unmapped.Count == 0)
        {
            sb.AppendLine("  (없음)");
        }
        else
        {
            for (int i = 0; i < unmapped.Count; i++)
            {
                AuditRecord rec = unmapped[i];
                sb.AppendLine($"  - {rec.NormalizedPath}{BuildSourceSummary(rec)}");
            }
        }

        // Category 4: CSV Token Integrity
        sb.AppendLine();
        sb.AppendLine($"[4. StringText.csv {{GLYPH:...}} 토큰 정합성 검사] (오류: {csvAudit.InvalidTokenMessages.Count}건 / 총 {csvAudit.TotalTokenOccurrences}회, 고유 {csvAudit.UniqueTokens.Count}종)");
        if (!csvAudit.CsvLoaded)
        {
            sb.AppendLine($"  ! '{StringTextCsvAssetPath}' 파일을 로드하지 못했습니다.");
        }
        else
        {
            if (csvAudit.UniqueTokens.Count > 0)
            {
                sb.AppendLine("  사용 중인 토큰: " + string.Join(", ", csvAudit.UniqueTokens.Select(t => "{GLYPH:" + t + "}")));
            }

            if (csvAudit.InvalidTokenMessages.Count == 0)
            {
                sb.AppendLine("  (오류 없음 - 모든 토큰이 ActionMaps.inputactions와 일치)");
            }
            else
            {
                for (int i = 0; i < csvAudit.InvalidTokenMessages.Count; i++)
                {
                    sb.AppendLine("  ! " + csvAudit.InvalidTokenMessages[i]);
                }
            }
        }

        // Category 5: Residual Hardcoded Key/Pad Sprites in CSV
        sb.AppendLine();
        sb.AppendLine($"[5. StringText.csv 잔여 하드코딩 키 <sprite> 검사] ({csvAudit.ResidualSpriteMessages.Count}건)");
        if (!csvAudit.CsvLoaded)
        {
            sb.AppendLine($"  ! '{StringTextCsvAssetPath}' 파일을 로드하지 못했습니다.");
        }
        else if (csvAudit.ResidualSpriteMessages.Count == 0)
        {
            sb.AppendLine("  (없음)");
        }
        else
        {
            for (int i = 0; i < csvAudit.ResidualSpriteMessages.Count; i++)
            {
                sb.AppendLine("  ! " + csvAudit.ResidualSpriteMessages[i]);
            }
        }

        // Registered sprite table reference
        sb.AppendLine();
        sb.AppendLine($"[참고: font_image.asset spriteCharacterTable 등록 목록] ({registeredOrdered.Count}개)");
        sb.AppendLine("  " + string.Join(", ", registeredOrdered));

        bool hasIssues =
            !csvAudit.CsvLoaded ||
            missing.Count > 0 ||
            unmapped.Count > 0 ||
            csvAudit.InvalidTokenMessages.Count > 0 ||
            csvAudit.ResidualSpriteMessages.Count > 0;

        if (!hasIssues)
        {
            Debug.Log(sb.ToString());
        }
        else
        {
            Debug.LogWarning(sb.ToString());
        }
    }

    private static CsvAuditResult AuditStringTextCsv(InputActionAsset actionAsset, Dictionary<string, AuditRecord> records)
    {
        CsvAuditResult result = new CsvAuditResult();
        TextAsset csvAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(StringTextCsvAssetPath);
        if (csvAsset == null || string.IsNullOrEmpty(csvAsset.text))
        {
            result.CsvLoaded = false;
            return result;
        }

        result.CsvLoaded = true;
        string[] lines = csvAsset.text.Split(new[] { '\n' }, StringSplitOptions.None);
        if (lines.Length == 0)
        {
            return result;
        }

        string[] headers = lines[0].TrimEnd('\r').Split('|');

        for (int lineIndex = 1; lineIndex < lines.Length; lineIndex++)
        {
            string rawLine = lines[lineIndex].TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            string[] cols = rawLine.Split('|');
            if (cols.Length < 2 || string.IsNullOrWhiteSpace(cols[0]))
            {
                continue;
            }

            string rowKey = cols[1].Trim();

            for (int colIdx = 2; colIdx < cols.Length; colIdx++)
            {
                string colName = colIdx < headers.Length ? headers[colIdx].Trim() : $"Col{colIdx}";
                string cell = cols[colIdx];
                if (string.IsNullOrEmpty(cell))
                {
                    continue;
                }

                // 1) Residual hardcoded key_/pad_ <sprite> check
                MatchCollection spriteMatches = ResidualKeySpriteRegex.Matches(cell);
                for (int m = 0; m < spriteMatches.Count; m++)
                {
                    result.ResidualSpriteMessages.Add(
                        $"Line {lineIndex + 1} [{rowKey}][{colName}]: 잔여 하드코딩 태그 {spriteMatches[m].Value}");
                }

                // 2) {GLYPH:...} token scan & validation
                const string TokenPrefix = "{GLYPH:";
                int cursor = 0;
                while (cursor < cell.Length)
                {
                    int tokenStart = cell.IndexOf(TokenPrefix, cursor, StringComparison.Ordinal);
                    if (tokenStart < 0)
                    {
                        break;
                    }

                    int contentStart = tokenStart + TokenPrefix.Length;
                    int tokenEnd = cell.IndexOf('}', contentStart);
                    if (tokenEnd < 0)
                    {
                        result.InvalidTokenMessages.Add(
                            $"Line {lineIndex + 1} [{rowKey}][{colName}]: 닫히지 않은 토큰 '{cell.Substring(tokenStart)}'");
                        break;
                    }

                    result.TotalTokenOccurrences++;
                    string tokenContent = cell.Substring(contentStart, tokenEnd - contentStart).Trim();
                    result.UniqueTokens.Add(tokenContent);

                    ValidateAndRegisterCsvToken(actionAsset, records, rowKey, colName, lineIndex + 1, tokenContent, result);
                    cursor = tokenEnd + 1;
                }
            }
        }

        return result;
    }

    private static void ValidateAndRegisterCsvToken(
        InputActionAsset actionAsset,
        Dictionary<string, AuditRecord> records,
        string rowKey,
        string colName,
        int lineNumber,
        string tokenContent,
        CsvAuditResult result)
    {
        if (!InputGlyphManager.TryParseGlyphToken(tokenContent, out string actionPath, out string partName))
        {
            result.InvalidTokenMessages.Add(
                $"Line {lineNumber} [{rowKey}][{colName}]: 잘못된 토큰 구문 '{{GLYPH:{tokenContent}}}'");
            return;
        }

        InputAction action = actionAsset.FindAction(actionPath, throwIfNotFound: false);
        if (action == null)
        {
            result.InvalidTokenMessages.Add(
                $"Line {lineNumber} [{rowKey}][{colName}]: 존재하지 않는 액션 경로 '{{GLYPH:{tokenContent}}}'");
            return;
        }

        string csvSourceTag = $"{rowKey}({tokenContent})";

        if (string.IsNullOrEmpty(partName))
        {
            List<string> paths = CollectRequiredNormalizedPathsForAction(action);
            if (paths.Count == 0)
            {
                result.InvalidTokenMessages.Add(
                    $"Line {lineNumber} [{rowKey}][{colName}]: 유효한 바인딩이 없는 액션 '{{GLYPH:{tokenContent}}}'");
                return;
            }

            for (int i = 0; i < paths.Count; i++)
            {
                MarkCsvRequiredPath(records, paths[i], actionPath, csvSourceTag);
            }
            return;
        }

        if (!InputGlyphManager.IsSupportedDirectionPart(partName))
        {
            result.InvalidTokenMessages.Add(
                $"Line {lineNumber} [{rowKey}][{colName}]: 지원하지 않는 방향 파트 '{partName}' in '{{GLYPH:{tokenContent}}}' (허용: up/down/left/right)");
            return;
        }

        List<string> partPaths = CollectRequiredNormalizedPathsForActionPart(action, partName);
        if (partPaths.Count == 0)
        {
            result.InvalidTokenMessages.Add(
                $"Line {lineNumber} [{rowKey}][{colName}]: 액션 '{actionPath}'에 '{partName}' 파트 또는 방향성 패드 바인딩이 없습니다 ('{{GLYPH:{tokenContent}}}')");
            return;
        }

        for (int i = 0; i < partPaths.Count; i++)
        {
            MarkCsvRequiredPath(records, partPaths[i], actionPath + ":" + partName, csvSourceTag);
        }
    }

    private static List<string> CollectRequiredNormalizedPathsForAction(InputAction action)
    {
        List<string> results = new List<string>();
        var bindings = action.bindings;

        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];
            if (binding.isComposite)
            {
                int partEnd = i;
                string upNorm = null;
                string downNorm = null;
                string leftNorm = null;
                string rightNorm = null;
                List<string> partNorms = new List<string>(4);

                for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                {
                    partEnd = j;
                    InputBinding part = bindings[j];
                    if (string.IsNullOrEmpty(part.effectivePath))
                    {
                        continue;
                    }

                    string norm = InputGlyphManager.NormalizeBindingPath(part.effectivePath);
                    partNorms.Add(norm);

                    if (string.Equals(part.name, "up", StringComparison.OrdinalIgnoreCase)) upNorm = norm;
                    else if (string.Equals(part.name, "down", StringComparison.OrdinalIgnoreCase)) downNorm = norm;
                    else if (string.Equals(part.name, "left", StringComparison.OrdinalIgnoreCase)) leftNorm = norm;
                    else if (string.Equals(part.name, "right", StringComparison.OrdinalIgnoreCase)) rightNorm = norm;
                }

                i = partEnd;

                bool isStandardArrows =
                    string.Equals(upNorm, "keyboard/uparrow", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(downNorm, "keyboard/downarrow", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(leftNorm, "keyboard/leftarrow", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(rightNorm, "keyboard/rightarrow", StringComparison.OrdinalIgnoreCase);

                if (isStandardArrows)
                {
                    results.Add(InputGlyphManager.StandardArrowCompositeAuditKey);
                }
                else
                {
                    results.AddRange(partNorms);
                }
                continue;
            }

            if (binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath))
            {
                continue;
            }

            results.Add(InputGlyphManager.NormalizeBindingPath(binding.effectivePath));
        }

        return results;
    }

    private static List<string> CollectRequiredNormalizedPathsForActionPart(InputAction action, string normalizedPart)
    {
        List<string> results = new List<string>();
        var bindings = action.bindings;

        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];
            if (binding.isComposite)
            {
                int partEnd = i;
                for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                {
                    partEnd = j;
                    InputBinding part = bindings[j];
                    if (string.IsNullOrEmpty(part.effectivePath))
                    {
                        continue;
                    }

                    string bName = part.name != null ? part.name.Trim() : string.Empty;
                    if (string.Equals(bName, normalizedPart, StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(InputGlyphManager.NormalizeBindingPath(part.effectivePath));
                    }
                }
                i = partEnd;
                continue;
            }

            if (binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath))
            {
                continue;
            }

            string norm = InputGlyphManager.NormalizeBindingPath(binding.effectivePath);
            string dpadDir = "gamepad/dpad/" + normalizedPart;
            string lstickDir = "gamepad/leftstick/" + normalizedPart;
            string rstickDir = "gamepad/rightstick/" + normalizedPart;

            if (string.Equals(norm, "gamepad/dpad", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(norm, dpadDir, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(dpadDir);
            }
            else if (string.Equals(norm, "gamepad/leftstick", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(norm, lstickDir, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(lstickDir);
            }
            else if (string.Equals(norm, "gamepad/rightstick", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(norm, rstickDir, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(rstickDir);
            }
        }

        return results;
    }

    private static void MarkCsvRequiredPath(
        Dictionary<string, AuditRecord> records,
        string normalizedPath,
        string sourceAction,
        string csvSourceTag)
    {
        if (string.IsNullOrEmpty(normalizedPath))
        {
            return;
        }

        AuditRecord rec = GetOrCreateRecord(records, normalizedPath);
        rec.IsInCsvTokens = true;
        if (!string.IsNullOrEmpty(sourceAction))
        {
            rec.SourceActions.Add(sourceAction);
        }
        if (!string.IsNullOrEmpty(csvSourceTag))
        {
            rec.CsvSources.Add(csvSourceTag);
        }

        if (string.Equals(normalizedPath, InputGlyphManager.StandardArrowCompositeAuditKey, StringComparison.OrdinalIgnoreCase))
        {
            rec.ExpectedCandidates = new[] { InputGlyphManager.StandardArrowCompositeSpriteName };
        }
        else if (rec.ExpectedCandidates == null &&
                 InputGlyphManager.TryGetExpectedSpriteCandidates(normalizedPath, out string[] candidates))
        {
            rec.ExpectedCandidates = candidates;
        }
    }

    private static HashSet<string> CollectRegisteredSprites(TMP_SpriteAsset spriteAsset, out List<string> orderedNames)
    {
        HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
        orderedNames = new List<string>();

        if (spriteAsset.spriteCharacterTable == null)
        {
            return set;
        }

        for (int i = 0; i < spriteAsset.spriteCharacterTable.Count; i++)
        {
            TMP_SpriteCharacter ch = spriteAsset.spriteCharacterTable[i];
            if (ch == null || string.IsNullOrEmpty(ch.name))
            {
                continue;
            }

            if (set.Add(ch.name))
            {
                orderedNames.Add(ch.name);
            }
        }

        return set;
    }

    private static void CollectActionMapBindings(InputActionAsset asset, Dictionary<string, AuditRecord> records)
    {
        foreach (InputActionMap map in asset.actionMaps)
        {
            foreach (InputAction action in map.actions)
            {
                string fullActionPath = map.name + "/" + action.name;
                bool isNavTarget = NavigationTargetActions.Contains(fullActionPath);
                var bindings = action.bindings;

                for (int i = 0; i < bindings.Count; i++)
                {
                    InputBinding binding = bindings[i];

                    if (binding.isComposite)
                    {
                        int partEnd = i;
                        string upNorm = null;
                        string downNorm = null;
                        string leftNorm = null;
                        string rightNorm = null;
                        List<string> partNorms = new List<string>(4);

                        for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                        {
                            partEnd = j;
                            InputBinding part = bindings[j];
                            if (string.IsNullOrEmpty(part.effectivePath))
                            {
                                continue;
                            }

                            string norm = InputGlyphManager.NormalizeBindingPath(part.effectivePath);
                            partNorms.Add(norm);

                            if (string.Equals(part.name, "up", StringComparison.OrdinalIgnoreCase)) upNorm = norm;
                            else if (string.Equals(part.name, "down", StringComparison.OrdinalIgnoreCase)) downNorm = norm;
                            else if (string.Equals(part.name, "left", StringComparison.OrdinalIgnoreCase)) leftNorm = norm;
                            else if (string.Equals(part.name, "right", StringComparison.OrdinalIgnoreCase)) rightNorm = norm;
                        }

                        i = partEnd;

                        bool isStandardArrows =
                            string.Equals(upNorm, "keyboard/uparrow", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(downNorm, "keyboard/downarrow", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(leftNorm, "keyboard/leftarrow", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(rightNorm, "keyboard/rightarrow", StringComparison.OrdinalIgnoreCase);

                        if (isStandardArrows)
                        {
                            AuditRecord compRec = GetOrCreateRecord(records, InputGlyphManager.StandardArrowCompositeAuditKey);
                            compRec.ExpectedCandidates = new[] { InputGlyphManager.StandardArrowCompositeSpriteName };
                            compRec.IsInActionMaps = true;
                            if (isNavTarget) compRec.IsInNavigationTargets = true;
                            compRec.SourceActions.Add(fullActionPath);
                        }
                        else
                        {
                            // Non-standard or partial directional composite (e.g. Player/Move left/right): audit individual keys
                            for (int p = 0; p < partNorms.Count; p++)
                            {
                                RegisterBindingRecord(records, partNorms[p], fullActionPath, isNavTarget);
                            }
                        }

                        continue;
                    }

                    if (binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath))
                    {
                        continue;
                    }

                    string normalized = InputGlyphManager.NormalizeBindingPath(binding.effectivePath);
                    RegisterBindingRecord(records, normalized, fullActionPath, isNavTarget);
                }
            }
        }
    }

    private static void RegisterBindingRecord(
        Dictionary<string, AuditRecord> records,
        string normalizedPath,
        string fullActionPath,
        bool isNavTarget)
    {
        if (string.IsNullOrEmpty(normalizedPath))
        {
            return;
        }

        AuditRecord rec = GetOrCreateRecord(records, normalizedPath);
        rec.IsInActionMaps = true;
        if (isNavTarget)
        {
            rec.IsInNavigationTargets = true;
        }

        rec.SourceActions.Add(fullActionPath);
        if (rec.ExpectedCandidates == null &&
            InputGlyphManager.TryGetExpectedSpriteCandidates(normalizedPath, out string[] candidates))
        {
            rec.ExpectedCandidates = candidates;
        }
    }

    private static AuditRecord GetOrCreateRecord(Dictionary<string, AuditRecord> records, string normalizedPath)
    {
        if (!records.TryGetValue(normalizedPath, out AuditRecord rec))
        {
            rec = new AuditRecord { NormalizedPath = normalizedPath };
            records[normalizedPath] = rec;
        }
        return rec;
    }

    private static string BuildSourceSummary(AuditRecord rec)
    {
        List<string> parts = new List<string>(2);
        if (rec.SourceActions.Count > 0)
        {
            parts.Add("actions: " + string.Join(", ", rec.SourceActions));
        }
        if (rec.CsvSources.Count > 0)
        {
            parts.Add("csv: " + string.Join(", ", rec.CsvSources));
        }

        return parts.Count > 0 ? "  <-- [" + string.Join(" | ", parts) + "]" : "  (Rebindable)";
    }

    private static string BuildAliasNote(AuditRecord rec)
    {
        if (rec.ExpectedCandidates == null || rec.ExpectedCandidates.Length <= 1)
        {
            return string.Empty;
        }

        if (!string.Equals(rec.MatchedSpriteName, rec.ExpectedCandidates[0], StringComparison.Ordinal))
        {
            if (string.Equals(rec.NormalizedPath, "keyboard/equals", StringComparison.OrdinalIgnoreCase))
            {
                return $" [기존 에셋 별칭 매칭 / 표준명: {rec.ExpectedCandidates[0]} - key_+ 그림이 '=' 키 표기와 일치하는지 확인 필요]";
            }

            return $" [기존 에셋 별칭 매칭 / 표준명: {rec.ExpectedCandidates[0]}]";
        }

        return string.Empty;
    }
}
#endif

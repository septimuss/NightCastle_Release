#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;

namespace NightCastle.Editor.Localization
{
    public static class LocalizationValidator
    {
        private const string MenuPath = "Tools/Localization/2. Validate Localization Data";

        public enum IssueSeverity
        {
            Error,
            Warning
        }

        public sealed class ValidationIssue
        {
            public IssueSeverity Severity;
            public string Category;
            public string Table;
            public string Language;
            public int LineNumber;
            public string KeyOrIndex;
            public string Message;
        }

        public sealed class SpriteAssetRecord
        {
            public string Name;
            public string AssetPath;
            public int DirectSpriteCount;
            public readonly HashSet<string> ExactSpriteNames = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> CaseInsensitiveLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public sealed class SpriteAssetCatalog
        {
            public readonly List<SpriteAssetRecord> Assets = new List<SpriteAssetRecord>();
            public readonly Dictionary<string, SpriteAssetRecord> AssetsByName =
                new Dictionary<string, SpriteAssetRecord>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> AllExactSpriteNames = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> AllCaseInsensitiveLookup =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public void AddAsset(SpriteAssetRecord record)
            {
                if (record == null)
                {
                    return;
                }

                Assets.Add(record);
                if (!string.IsNullOrEmpty(record.Name) && !AssetsByName.ContainsKey(record.Name))
                {
                    AssetsByName.Add(record.Name, record);
                }

                foreach (string spriteName in record.ExactSpriteNames)
                {
                    AllExactSpriteNames.Add(spriteName);
                    if (!AllCaseInsensitiveLookup.ContainsKey(spriteName))
                    {
                        AllCaseInsensitiveLookup.Add(spriteName, spriteName);
                    }
                }
            }
        }

        public sealed class LanguageSummary
        {
            public LanguageConfigEntry Config;
            public int ExportedStringRows = -1;
            public int ExportedDialogRows = -1;
            public bool StringTableMatched;
            public bool DialogTableMatched;
            public int EmptyStringCells;
            public int EmptyDialogCells;
        }

        public sealed class ValidationResult
        {
            public int SourceStringRowCount;
            public int SourceDialogRowCount;
            public int TotalSpriteNameReferences;
            public int EmptyCellRowCount;
            public string ReportFullPath;
            public readonly List<LanguageSummary> LanguageSummaries = new List<LanguageSummary>();
            public readonly List<SpriteAssetRecord> DiscoveredSpriteAssets = new List<SpriteAssetRecord>();
            public readonly List<ValidationIssue> Issues = new List<ValidationIssue>();

            public int ErrorCount => Issues.Count(i => i.Severity == IssueSeverity.Error);
            public int WarningCount => Issues.Count(i => i.Severity == IssueSeverity.Warning);
            public bool Passed => ErrorCount == 0;
        }

        [NCCommand("loc.validate", "Localization", "로컬라이징 데이터 검증", NCTab.Routine, NCAction.Report,
            "언어별 데이터의 오류와 경고를 검사하고 보고서를 갱신합니다.", 20, Legacy = MenuPath)]
        public static void ValidateLocalizationDataMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LocalizationValidator] Play Mode에서는 실행할 수 없습니다. Edit Mode에서 다시 실행하세요.");
                return;
            }

            string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
            SpriteAssetCatalog spriteCatalog = BuildProjectSpriteCatalog();
            HashSet<string> validEStringTypes = new HashSet<string>(Enum.GetNames(typeof(EStringType)), StringComparer.Ordinal);
            HashSet<string> validEEmotions = new HashSet<string>(Enum.GetNames(typeof(EEmotionType)), StringComparer.Ordinal);

            ValidationResult result = Validate(projectRoot, validEStringTypes, validEEmotions, spriteCatalog);

            if (!result.Passed)
            {
                Debug.LogError(
                    $"[LocalizationValidator] 검증 실패: Error {result.ErrorCount}건, Warning {result.WarningCount}건.\n" +
                    $"- 리포트: {result.ReportFullPath}");
            }
            else
            {
                Debug.Log(
                    $"[LocalizationValidator] 검증 통과 (구조 오류 0건).\n" +
                    $"- Error: 0건, Warning: {result.WarningCount}건 (빈 셀 행: {result.EmptyCellRowCount}행)\n" +
                    $"- 검사 대상: StringText {result.SourceStringRowCount}행, DialogText {result.SourceDialogRowCount}행, " +
                    $"언어 {result.LanguageSummaries.Count}개, TMP_SpriteAsset {result.DiscoveredSpriteAssets.Count}개 (<sprite name> 참조 {result.TotalSpriteNameReferences}건)\n" +
                    $"- 리포트: {result.ReportFullPath}");
            }
        }

        public static ValidationResult Validate(
            string projectRoot,
            HashSet<string> validEStringTypes,
            HashSet<string> validEEmotions,
            SpriteAssetCatalog spriteCatalog)
        {
            ValidationResult result = new ValidationResult();
            if (spriteCatalog != null)
            {
                result.DiscoveredSpriteAssets.AddRange(spriteCatalog.Assets);
            }

            // 1. LanguageConfig.csv 로드 및 구조 검사
            List<string> configErrors = new List<string>();
            bool configLoaded = LanguageConfigLoader.TryLoad(projectRoot, out List<LanguageConfigEntry> languages, configErrors);
            for (int i = 0; i < configErrors.Count; i++)
            {
                AddIssue(result, IssueSeverity.Error, "Config", "LanguageConfig", "-", 0, "-", configErrors[i]);
            }

            for (int i = 0; i < languages.Count; i++)
            {
                result.LanguageSummaries.Add(new LanguageSummary { Config = languages[i] });
            }

            // 2. 통합 원본 CSV 로드 및 구조 검사
            string stringSourceFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.SourceStringTextAssetPath);
            string dialogSourceFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.SourceDialogTextAssetPath);

            List<string> stringParseErrors = new List<string>();
            bool stringParsed = PipeTableParser.TryParseFile(
                stringSourceFullPath,
                LocalizationPipelinePaths.SourceStringTextAssetPath,
                out PipeTable stringTable,
                stringParseErrors);
            for (int i = 0; i < stringParseErrors.Count; i++)
            {
                AddIssue(result, IssueSeverity.Error, "SourceStructure", "StringText", "ALL", 0, "-", stringParseErrors[i]);
            }

            List<string> dialogParseErrors = new List<string>();
            bool dialogParsed = PipeTableParser.TryParseFile(
                dialogSourceFullPath,
                LocalizationPipelinePaths.SourceDialogTextAssetPath,
                out PipeTable dialogTable,
                dialogParseErrors);
            for (int i = 0; i < dialogParseErrors.Count; i++)
            {
                AddIssue(result, IssueSeverity.Error, "SourceStructure", "DialogText", "ALL", 0, "-", dialogParseErrors[i]);
            }

            if (stringTable != null)
            {
                result.SourceStringRowCount = stringTable.Rows.Count;
            }
            if (dialogTable != null)
            {
                result.SourceDialogRowCount = dialogTable.Rows.Count;
            }

            HashSet<string> emptyCellRowKeys = new HashSet<string>(StringComparer.Ordinal);

            // 3. StringText 통합 원본 검증 (중복 Index/Enum, EStringType 매핑, 빈 셀, <sprite>, 5개 언어 1:1 일치)
            if (stringParsed && stringTable != null)
            {
                ValidateStringTextTable(
                    projectRoot,
                    stringTable,
                    configLoaded ? languages : new List<LanguageConfigEntry>(),
                    result.LanguageSummaries,
                    validEStringTypes,
                    spriteCatalog,
                    emptyCellRowKeys,
                    result);
            }

            // 4. DialogText 통합 원본 검증 (중복 Index, 메타데이터, 빈 셀, <sprite>, 5개 언어 1:1 일치)
            if (dialogParsed && dialogTable != null)
            {
                ValidateDialogTextTable(
                    projectRoot,
                    dialogTable,
                    configLoaded ? languages : new List<LanguageConfigEntry>(),
                    result.LanguageSummaries,
                    validEEmotions,
                    spriteCatalog,
                    emptyCellRowKeys,
                    result);
            }

            result.EmptyCellRowCount = emptyCellRowKeys.Count;

            // 5. Validation_Report.md 생성
            string reportFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.GetValidationReportRelativePath());
            result.ReportFullPath = reportFullPath;

            string reportMarkdown = BuildValidationReportMarkdown(result);
            LocalizationFileIO.WriteUtf8NoBomIfChanged(reportFullPath, reportMarkdown, normalizeLineEndingsToLf: true);

            return result;
        }

        private static void ValidateStringTextTable(
            string projectRoot,
            PipeTable source,
            List<LanguageConfigEntry> languages,
            List<LanguageSummary> summaries,
            HashSet<string> validEStringTypes,
            SpriteAssetCatalog spriteCatalog,
            HashSet<string> emptyCellRowKeys,
            ValidationResult result)
        {
            int indexCol = source.GetColumnIndex("Index");
            int enumCol = source.GetColumnIndex("Enum");

            if (indexCol < 0)
            {
                AddIssue(result, IssueSeverity.Error, "SourceHeader", "StringText", "ALL", 1, "-", "필수 헤더 'Index'가 누락되었습니다.");
            }
            if (enumCol < 0)
            {
                AddIssue(result, IssueSeverity.Error, "SourceHeader", "StringText", "ALL", 1, "-", "필수 헤더 'Enum'이 누락되었습니다.");
            }
            if (indexCol < 0 || enumCol < 0)
            {
                return;
            }

            Dictionary<string, int> seenIndices = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> seenEnums = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> presentEnums = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < source.Rows.Count; i++)
            {
                PipeTableRow row = source.Rows[i];
                string idxRaw = row.Cells[indexCol];
                string enumRaw = row.Cells[enumCol];
                string idxTrimmed = idxRaw.Trim();
                string enumTrimmed = enumRaw.Trim();

                if (!int.TryParse(idxTrimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    AddIssue(result, IssueSeverity.Error, "InvalidIndex", "StringText", "ALL", row.LineNumber, idxRaw,
                        $"Index 값이 정수가 아닙니다: '{idxRaw}'");
                }
                else if (seenIndices.TryGetValue(idxTrimmed, out int firstLine))
                {
                    AddIssue(result, IssueSeverity.Error, "DuplicateIndex", "StringText", "ALL", row.LineNumber, idxTrimmed,
                        $"중복된 Index '{idxTrimmed}' (최초 출현: L{firstLine})");
                }
                else
                {
                    seenIndices.Add(idxTrimmed, row.LineNumber);
                }

                if (string.IsNullOrEmpty(enumTrimmed))
                {
                    AddIssue(result, IssueSeverity.Error, "UnknownEStringType", "StringText", "ALL", row.LineNumber, idxTrimmed,
                        "Enum 키가 비어 있습니다.");
                }
                else
                {
                    if (seenEnums.TryGetValue(enumTrimmed, out int firstEnumLine))
                    {
                        AddIssue(result, IssueSeverity.Error, "DuplicateEnum", "StringText", "ALL", row.LineNumber, enumTrimmed,
                            $"중복된 Enum '{enumTrimmed}' (최초 출현: L{firstEnumLine})");
                    }
                    else
                    {
                        seenEnums.Add(enumTrimmed, row.LineNumber);
                    }

                    presentEnums.Add(enumTrimmed);

                    if (validEStringTypes != null && !validEStringTypes.Contains(enumRaw))
                    {
                        AddIssue(result, IssueSeverity.Error, "UnknownEStringType", "StringText", "ALL", row.LineNumber,
                            $"{idxTrimmed} / {enumRaw}",
                            $"StringText.cs의 EStringType에 대응하지 않는 UI 키입니다: '{enumRaw}'");
                    }
                }
            }

            if (validEStringTypes != null)
            {
                foreach (string enumName in validEStringTypes.OrderBy(n => n, StringComparer.Ordinal))
                {
                    if (!presentEnums.Contains(enumName))
                    {
                        AddIssue(result, IssueSeverity.Warning, "UnusedEStringType", "StringText", "ALL", 0, enumName,
                            $"EStringType에 정의되어 있으나 StringText.csv에 행이 없습니다: '{enumName}'");
                    }
                }
            }

            // 언어별 빈 셀, <sprite> 검사 및 산출물 1:1 비교
            for (int l = 0; l < languages.Count; l++)
            {
                LanguageConfigEntry lang = languages[l];
                LanguageSummary summary = summaries[l];
                int langCol = source.GetColumnIndex(lang.Code);
                if (langCol < 0)
                {
                    AddIssue(result, IssueSeverity.Error, "SourceHeader", "StringText", lang.Code, 1, "-",
                        $"통합 StringText.csv 헤더에 언어 열 '{lang.Code}'이(가) 없습니다.");
                    continue;
                }

                for (int i = 0; i < source.Rows.Count; i++)
                {
                    PipeTableRow row = source.Rows[i];
                    string text = row.Cells[langCol];
                    string keyLabel = $"{row.Cells[indexCol]} / {row.Cells[enumCol]}";

                    if (text.Trim().Length == 0)
                    {
                        summary.EmptyStringCells++;
                        emptyCellRowKeys.Add("StringText:" + row.LineNumber);
                        string emptyKind = text.Length == 0 ? "빈 셀" : $"공백 전용 셀(길이 {text.Length})";
                        AddIssue(result, IssueSeverity.Warning, "EmptyCell", "StringText", lang.Code, row.LineNumber, keyLabel,
                            $"앞뒤 공백 제거 후 비어 있음 ({emptyKind}) — 런타임 EN 폴백 대상");
                    }

                    ValidateSpriteTagsInCell("StringText", lang.Code, row.LineNumber, keyLabel, text, spriteCatalog, result);
                }

                // 산출물 1:1 검증
                summary.StringTableMatched = ValidateExportedStringText(
                    projectRoot,
                    source,
                    indexCol,
                    enumCol,
                    langCol,
                    lang.Code,
                    out int exportedRowCount,
                    result);
                summary.ExportedStringRows = exportedRowCount;
            }
        }

        private static bool ValidateExportedStringText(
            string projectRoot,
            PipeTable source,
            int srcIndexCol,
            int srcEnumCol,
            int srcLangCol,
            string languageCode,
            out int exportedRowCount,
            ValidationResult result)
        {
            exportedRowCount = -1;
            int errorStart = result.ErrorCount;

            string assetPath = LocalizationPipelinePaths.GetPerLanguageStringTextAssetPath(languageCode);
            string fullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, assetPath);

            if (!File.Exists(fullPath))
            {
                AddIssue(result, IssueSeverity.Error, "MissingExport", "StringText", languageCode, 0, "-",
                    $"언어별 산출물 파일이 존재하지 않습니다: '{assetPath}' (먼저 '1. Export Per-Language CSVs'를 실행하세요)");
                return false;
            }

            List<string> parseErrors = new List<string>();
            if (!PipeTableParser.TryParseFile(fullPath, assetPath, out PipeTable exported, parseErrors))
            {
                for (int i = 0; i < parseErrors.Count; i++)
                {
                    AddIssue(result, IssueSeverity.Error, "ExportStructure", "StringText", languageCode, 0, "-", parseErrors[i]);
                }
                return false;
            }

            exportedRowCount = exported.Rows.Count;

            if (exported.HadBom)
            {
                AddIssue(result, IssueSeverity.Warning, "EncodingFormat", "StringText", languageCode, 1, "-",
                    $"산출물 파일에 UTF-8 BOM이 포함되어 있습니다 (UTF-8 without BOM 권장): '{assetPath}'");
            }
            if (exported.HasCrLf)
            {
                AddIssue(result, IssueSeverity.Warning, "EncodingFormat", "StringText", languageCode, 0, "-",
                    $"산출물 파일에 CRLF 줄바꿈이 포함되어 있습니다 (LF 통일 권장): '{assetPath}'");
            }

            // 헤더 정확 일치 검사
            if (exported.Headers.Length != 3 ||
                !string.Equals(exported.Headers[0], "Index", StringComparison.Ordinal) ||
                !string.Equals(exported.Headers[1], "Enum", StringComparison.Ordinal) ||
                !string.Equals(exported.Headers[2], "Text", StringComparison.Ordinal))
            {
                AddIssue(result, IssueSeverity.Error, "ExportHeader", "StringText", languageCode, 1, "-",
                    $"헤더 불일치 (기대: 'Index|Enum|Text', 실제: '{string.Join("|", exported.Headers)}')");
                return false;
            }

            // 행 수 비교
            if (exported.Rows.Count != source.Rows.Count)
            {
                AddIssue(result, IssueSeverity.Error, "RowCountMismatch", "StringText", languageCode, 0, "-",
                    $"행 수 불일치 (통합 원본: {source.Rows.Count}행, 산출물: {exported.Rows.Count}행)");
            }

            // Index 집합 비교
            CompareKeySets("StringText", languageCode, "Index",
                source.Rows.Select(r => r.Cells[srcIndexCol]),
                exported.Rows.Select(r => r.Cells[0]),
                result);

            // Enum 집합 비교
            CompareKeySets("StringText", languageCode, "Enum",
                source.Rows.Select(r => r.Cells[srcEnumCol]),
                exported.Rows.Select(r => r.Cells[1]),
                result);

            // 행 순서·메타데이터·본문 1:1 비교
            int compareCount = Math.Min(source.Rows.Count, exported.Rows.Count);
            for (int i = 0; i < compareCount; i++)
            {
                PipeTableRow srcRow = source.Rows[i];
                PipeTableRow expRow = exported.Rows[i];
                string keyLabel = $"{srcRow.Cells[srcIndexCol]} / {srcRow.Cells[srcEnumCol]}";

                if (!string.Equals(srcRow.Cells[srcIndexCol], expRow.Cells[0], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "MetadataMismatch", "StringText", languageCode, expRow.LineNumber, keyLabel,
                        $"Index 불일치 (원본: '{srcRow.Cells[srcIndexCol]}', 산출물: '{expRow.Cells[0]}')");
                }

                if (!string.Equals(srcRow.Cells[srcEnumCol], expRow.Cells[1], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "MetadataMismatch", "StringText", languageCode, expRow.LineNumber, keyLabel,
                        $"Enum 불일치 (원본: '{srcRow.Cells[srcEnumCol]}', 산출물: '{expRow.Cells[1]}')");
                }

                if (!string.Equals(srcRow.Cells[srcLangCol], expRow.Cells[2], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "BodyMismatch", "StringText", languageCode, expRow.LineNumber, keyLabel,
                        "통합 원본과 언어별 산출물의 본문 텍스트가 1:1 일치하지 않습니다.");
                }
            }

            return result.ErrorCount == errorStart;
        }

        private static void ValidateDialogTextTable(
            string projectRoot,
            PipeTable source,
            List<LanguageConfigEntry> languages,
            List<LanguageSummary> summaries,
            HashSet<string> validEEmotions,
            SpriteAssetCatalog spriteCatalog,
            HashSet<string> emptyCellRowKeys,
            ValidationResult result)
        {
            int indexCol = source.GetColumnIndex("Index");
            int groupCol = source.GetColumnIndex("GroupID");
            int charCol = source.GetColumnIndex("CharacterID");
            int emotionCol = source.GetColumnIndex("Emotion");

            if (indexCol < 0) AddIssue(result, IssueSeverity.Error, "SourceHeader", "DialogText", "ALL", 1, "-", "필수 헤더 'Index'가 누락되었습니다.");
            if (groupCol < 0) AddIssue(result, IssueSeverity.Error, "SourceHeader", "DialogText", "ALL", 1, "-", "필수 헤더 'GroupID'가 누락되었습니다.");
            if (charCol < 0) AddIssue(result, IssueSeverity.Error, "SourceHeader", "DialogText", "ALL", 1, "-", "필수 헤더 'CharacterID'가 누락되었습니다.");
            if (emotionCol < 0) AddIssue(result, IssueSeverity.Error, "SourceHeader", "DialogText", "ALL", 1, "-", "필수 헤더 'Emotion'이 누락되었습니다.");

            if (indexCol < 0 || groupCol < 0 || charCol < 0 || emotionCol < 0)
            {
                return;
            }

            Dictionary<string, int> seenIndices = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < source.Rows.Count; i++)
            {
                PipeTableRow row = source.Rows[i];
                string idxRaw = row.Cells[indexCol];
                string grpRaw = row.Cells[groupCol];
                string chrRaw = row.Cells[charCol];
                string emoRaw = row.Cells[emotionCol];
                string idxTrimmed = idxRaw.Trim();

                if (!int.TryParse(idxTrimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    AddIssue(result, IssueSeverity.Error, "InvalidIndex", "DialogText", "ALL", row.LineNumber, idxRaw,
                        $"Index 값이 정수가 아닙니다: '{idxRaw}'");
                }
                else if (seenIndices.TryGetValue(idxTrimmed, out int firstLine))
                {
                    AddIssue(result, IssueSeverity.Error, "DuplicateIndex", "DialogText", "ALL", row.LineNumber, idxTrimmed,
                        $"중복된 Index '{idxTrimmed}' (최초 출현: L{firstLine})");
                }
                else
                {
                    seenIndices.Add(idxTrimmed, row.LineNumber);
                }

                if (!int.TryParse(grpRaw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    AddIssue(result, IssueSeverity.Error, "InvalidMetadata", "DialogText", "ALL", row.LineNumber, idxTrimmed,
                        $"GroupID 값이 정수가 아닙니다: '{grpRaw}'");
                }

                if (!int.TryParse(chrRaw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    AddIssue(result, IssueSeverity.Error, "InvalidMetadata", "DialogText", "ALL", row.LineNumber, idxTrimmed,
                        $"CharacterID 값이 정수가 아닙니다: '{chrRaw}'");
                }

                if (validEEmotions != null && !validEEmotions.Contains(emoRaw))
                {
                    AddIssue(result, IssueSeverity.Warning, "UnknownEmotion", "DialogText", "ALL", row.LineNumber, idxTrimmed,
                        $"EEmotionType에 정의되지 않은 Emotion 값입니다: '{emoRaw}'");
                }
            }

            for (int l = 0; l < languages.Count; l++)
            {
                LanguageConfigEntry lang = languages[l];
                LanguageSummary summary = summaries[l];
                int langCol = source.GetColumnIndex(lang.Code);
                if (langCol < 0)
                {
                    AddIssue(result, IssueSeverity.Error, "SourceHeader", "DialogText", lang.Code, 1, "-",
                        $"통합 DialogText.csv 헤더에 언어 열 '{lang.Code}'이(가) 없습니다.");
                    continue;
                }

                for (int i = 0; i < source.Rows.Count; i++)
                {
                    PipeTableRow row = source.Rows[i];
                    string text = row.Cells[langCol];
                    string keyLabel = $"{row.Cells[indexCol]} (Group {row.Cells[groupCol]})";

                    if (text.Trim().Length == 0)
                    {
                        summary.EmptyDialogCells++;
                        emptyCellRowKeys.Add("DialogText:" + row.LineNumber);
                        string emptyKind = text.Length == 0 ? "빈 셀" : $"공백 전용 셀(길이 {text.Length})";
                        AddIssue(result, IssueSeverity.Warning, "EmptyCell", "DialogText", lang.Code, row.LineNumber, keyLabel,
                            $"앞뒤 공백 제거 후 비어 있음 ({emptyKind}) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상");
                    }

                    ValidateSpriteTagsInCell("DialogText", lang.Code, row.LineNumber, keyLabel, text, spriteCatalog, result);
                }

                summary.DialogTableMatched = ValidateExportedDialogText(
                    projectRoot,
                    source,
                    indexCol,
                    groupCol,
                    charCol,
                    emotionCol,
                    langCol,
                    lang.Code,
                    out int exportedRowCount,
                    result);
                summary.ExportedDialogRows = exportedRowCount;
            }
        }

        private static bool ValidateExportedDialogText(
            string projectRoot,
            PipeTable source,
            int srcIndexCol,
            int srcGroupCol,
            int srcCharCol,
            int srcEmotionCol,
            int srcLangCol,
            string languageCode,
            out int exportedRowCount,
            ValidationResult result)
        {
            exportedRowCount = -1;
            int errorStart = result.ErrorCount;

            string assetPath = LocalizationPipelinePaths.GetPerLanguageDialogTextAssetPath(languageCode);
            string fullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, assetPath);

            if (!File.Exists(fullPath))
            {
                AddIssue(result, IssueSeverity.Error, "MissingExport", "DialogText", languageCode, 0, "-",
                    $"언어별 산출물 파일이 존재하지 않습니다: '{assetPath}' (먼저 '1. Export Per-Language CSVs'를 실행하세요)");
                return false;
            }

            List<string> parseErrors = new List<string>();
            if (!PipeTableParser.TryParseFile(fullPath, assetPath, out PipeTable exported, parseErrors))
            {
                for (int i = 0; i < parseErrors.Count; i++)
                {
                    AddIssue(result, IssueSeverity.Error, "ExportStructure", "DialogText", languageCode, 0, "-", parseErrors[i]);
                }
                return false;
            }

            exportedRowCount = exported.Rows.Count;

            if (exported.HadBom)
            {
                AddIssue(result, IssueSeverity.Warning, "EncodingFormat", "DialogText", languageCode, 1, "-",
                    $"산출물 파일에 UTF-8 BOM이 포함되어 있습니다 (UTF-8 without BOM 권장): '{assetPath}'");
            }
            if (exported.HasCrLf)
            {
                AddIssue(result, IssueSeverity.Warning, "EncodingFormat", "DialogText", languageCode, 0, "-",
                    $"산출물 파일에 CRLF 줄바꿈이 포함되어 있습니다 (LF 통일 권장): '{assetPath}'");
            }

            if (exported.Headers.Length != 5 ||
                !string.Equals(exported.Headers[0], "Index", StringComparison.Ordinal) ||
                !string.Equals(exported.Headers[1], "GroupID", StringComparison.Ordinal) ||
                !string.Equals(exported.Headers[2], "CharacterID", StringComparison.Ordinal) ||
                !string.Equals(exported.Headers[3], "Emotion", StringComparison.Ordinal) ||
                !string.Equals(exported.Headers[4], "Text", StringComparison.Ordinal))
            {
                AddIssue(result, IssueSeverity.Error, "ExportHeader", "DialogText", languageCode, 1, "-",
                    $"헤더 불일치 (기대: 'Index|GroupID|CharacterID|Emotion|Text', 실제: '{string.Join("|", exported.Headers)}')");
                return false;
            }

            if (exported.Rows.Count != source.Rows.Count)
            {
                AddIssue(result, IssueSeverity.Error, "RowCountMismatch", "DialogText", languageCode, 0, "-",
                    $"행 수 불일치 (통합 원본: {source.Rows.Count}행, 산출물: {exported.Rows.Count}행)");
            }

            CompareKeySets("DialogText", languageCode, "Index",
                source.Rows.Select(r => r.Cells[srcIndexCol]),
                exported.Rows.Select(r => r.Cells[0]),
                result);

            int compareCount = Math.Min(source.Rows.Count, exported.Rows.Count);
            for (int i = 0; i < compareCount; i++)
            {
                PipeTableRow srcRow = source.Rows[i];
                PipeTableRow expRow = exported.Rows[i];
                string keyLabel = $"{srcRow.Cells[srcIndexCol]} (Group {srcRow.Cells[srcGroupCol]})";

                if (!string.Equals(srcRow.Cells[srcIndexCol], expRow.Cells[0], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "MetadataMismatch", "DialogText", languageCode, expRow.LineNumber, keyLabel,
                        $"Index 불일치 (원본: '{srcRow.Cells[srcIndexCol]}', 산출물: '{expRow.Cells[0]}')");
                }
                if (!string.Equals(srcRow.Cells[srcGroupCol], expRow.Cells[1], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "MetadataMismatch", "DialogText", languageCode, expRow.LineNumber, keyLabel,
                        $"GroupID 불일치 (원본: '{srcRow.Cells[srcGroupCol]}', 산출물: '{expRow.Cells[1]}')");
                }
                if (!string.Equals(srcRow.Cells[srcCharCol], expRow.Cells[2], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "MetadataMismatch", "DialogText", languageCode, expRow.LineNumber, keyLabel,
                        $"CharacterID 불일치 (원본: '{srcRow.Cells[srcCharCol]}', 산출물: '{expRow.Cells[2]}')");
                }
                if (!string.Equals(srcRow.Cells[srcEmotionCol], expRow.Cells[3], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "MetadataMismatch", "DialogText", languageCode, expRow.LineNumber, keyLabel,
                        $"Emotion 불일치 (원본: '{srcRow.Cells[srcEmotionCol]}', 산출물: '{expRow.Cells[3]}')");
                }
                if (!string.Equals(srcRow.Cells[srcLangCol], expRow.Cells[4], StringComparison.Ordinal))
                {
                    AddIssue(result, IssueSeverity.Error, "BodyMismatch", "DialogText", languageCode, expRow.LineNumber, keyLabel,
                        "통합 원본과 언어별 산출물의 대사 본문이 1:1 일치하지 않습니다.");
                }
            }

            return result.ErrorCount == errorStart;
        }

        private static void CompareKeySets(
            string tableName,
            string languageCode,
            string keyColumnName,
            IEnumerable<string> sourceKeys,
            IEnumerable<string> exportedKeys,
            ValidationResult result)
        {
            HashSet<string> srcSet = new HashSet<string>(sourceKeys, StringComparer.Ordinal);
            HashSet<string> expSet = new HashSet<string>(exportedKeys, StringComparer.Ordinal);

            List<string> missingInExport = srcSet.Except(expSet, StringComparer.Ordinal)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();
            List<string> extraInExport = expSet.Except(srcSet, StringComparer.Ordinal)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();

            if (missingInExport.Count > 0)
            {
                AddIssue(result, IssueSeverity.Error, "KeySetMismatch", tableName, languageCode, 0, keyColumnName,
                    $"산출물에 누락된 {keyColumnName} ({missingInExport.Count}건): {string.Join(", ", missingInExport.Take(10))}");
            }

            if (extraInExport.Count > 0)
            {
                AddIssue(result, IssueSeverity.Error, "KeySetMismatch", tableName, languageCode, 0, keyColumnName,
                    $"산출물에 초과된 {keyColumnName} ({extraInExport.Count}건): {string.Join(", ", extraInExport.Take(10))}");
            }
        }

        private static void ValidateSpriteTagsInCell(
            string tableName,
            string languageCode,
            int lineNumber,
            string keyLabel,
            string cellText,
            SpriteAssetCatalog spriteCatalog,
            ValidationResult result)
        {
            if (string.IsNullOrEmpty(cellText) || cellText.IndexOf('<') < 0)
            {
                return;
            }

            List<SpriteTagReference> spriteRefs = TmpRichTextUtility.ExtractSpriteTagReferences(cellText);
            for (int i = 0; i < spriteRefs.Count; i++)
            {
                SpriteTagReference sref = spriteRefs[i];
                if (!sref.HasNameAttribute)
                {
                    continue;
                }

                result.TotalSpriteNameReferences++;

                if (string.IsNullOrEmpty(sref.SpriteName))
                {
                    AddIssue(result, IssueSeverity.Error, "InvalidSpriteTag", tableName, languageCode, lineNumber, keyLabel,
                        $"<sprite> 태그의 name 속성이 비어 있습니다: `{sref.RawTag}`");
                    continue;
                }

                if (spriteCatalog == null || spriteCatalog.Assets.Count == 0)
                {
                    AddIssue(result, IssueSeverity.Error, "MissingSprite", tableName, languageCode, lineNumber, keyLabel,
                        $"프로젝트에서 TMP_SpriteAsset을 찾지 못해 스프라이트 '{sref.SpriteName}'을(를) 검증할 수 없습니다 (`{sref.RawTag}`).");
                    continue;
                }

                if (!string.IsNullOrEmpty(sref.AssetName))
                {
                    if (!spriteCatalog.AssetsByName.TryGetValue(sref.AssetName, out SpriteAssetRecord targetAsset))
                    {
                        AddIssue(result, IssueSeverity.Error, "MissingSpriteAsset", tableName, languageCode, lineNumber, keyLabel,
                            $"지정된 TMP_SpriteAsset '{sref.AssetName}'을(를) 찾을 수 없습니다 (`{sref.RawTag}`).");
                        continue;
                    }

                    if (!targetAsset.ExactSpriteNames.Contains(sref.SpriteName))
                    {
                        if (targetAsset.CaseInsensitiveLookup.TryGetValue(sref.SpriteName, out string actualName))
                        {
                            AddIssue(result, IssueSeverity.Warning, "SpriteCaseMismatch", tableName, languageCode, lineNumber, keyLabel,
                                $"TMP_SpriteAsset '{targetAsset.Name}'의 스프라이트 이름 대소문자 불일치: 태그='{sref.SpriteName}', 실제='{actualName}' (`{sref.RawTag}`)");
                        }
                        else
                        {
                            AddIssue(result, IssueSeverity.Error, "MissingSprite", tableName, languageCode, lineNumber, keyLabel,
                                $"TMP_SpriteAsset '{targetAsset.Name}'에 스프라이트 '{sref.SpriteName}'이(가) 존재하지 않습니다 (`{sref.RawTag}`).");
                        }
                    }

                    continue;
                }

                // 에셋 미지정(<sprite name="...">): 프로젝트 전체 TMP_SpriteAsset에서 존재 여부 검사
                if (!spriteCatalog.AllExactSpriteNames.Contains(sref.SpriteName))
                {
                    if (spriteCatalog.AllCaseInsensitiveLookup.TryGetValue(sref.SpriteName, out string actualName))
                    {
                        AddIssue(result, IssueSeverity.Warning, "SpriteCaseMismatch", tableName, languageCode, lineNumber, keyLabel,
                            $"스프라이트 이름 대소문자 불일치: 태그='{sref.SpriteName}', 실제='{actualName}' (`{sref.RawTag}`)");
                    }
                    else
                    {
                        AddIssue(result, IssueSeverity.Error, "MissingSprite", tableName, languageCode, lineNumber, keyLabel,
                            $"프로젝트 내 어떤 TMP_SpriteAsset에도 존재하지 않는 스프라이트 이름입니다: '{sref.SpriteName}' (`{sref.RawTag}`).");
                    }
                }
            }
        }

        private static SpriteAssetCatalog BuildProjectSpriteCatalog()
        {
            SpriteAssetCatalog catalog = new SpriteAssetCatalog();
            HashSet<TMP_SpriteAsset> visitedAssets = new HashSet<TMP_SpriteAsset>();

            List<string> spriteAssetPaths = AssetDatabase.FindAssets("t:TMP_SpriteAsset", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !string.IsNullOrEmpty(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            for (int i = 0; i < spriteAssetPaths.Count; i++)
            {
                string path = spriteAssetPaths[i];
                TMP_SpriteAsset asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(path);
                if (asset == null || !visitedAssets.Add(asset))
                {
                    continue;
                }

                catalog.AddAsset(CreateSpriteAssetRecord(asset, path));
            }

            TMP_SpriteAsset defaultSpriteAsset = TMP_Settings.defaultSpriteAsset;
            if (defaultSpriteAsset != null && visitedAssets.Add(defaultSpriteAsset))
            {
                string path = AssetDatabase.GetAssetPath(defaultSpriteAsset);
                if (string.IsNullOrEmpty(path))
                {
                    path = "(TMP_Settings.defaultSpriteAsset)";
                }
                catalog.AddAsset(CreateSpriteAssetRecord(defaultSpriteAsset, path));
            }

            return catalog;
        }

        private static SpriteAssetRecord CreateSpriteAssetRecord(TMP_SpriteAsset rootAsset, string assetPath)
        {
            SpriteAssetRecord record = new SpriteAssetRecord
            {
                Name = rootAsset.name,
                AssetPath = assetPath,
                DirectSpriteCount = 0
            };

            HashSet<TMP_SpriteAsset> chainVisited = new HashSet<TMP_SpriteAsset>();
            CollectSpritesRecursive(rootAsset, isRoot: true, chainVisited, record);
            return record;
        }

        private static void CollectSpritesRecursive(
            TMP_SpriteAsset asset,
            bool isRoot,
            HashSet<TMP_SpriteAsset> chainVisited,
            SpriteAssetRecord record)
        {
            if (asset == null || !chainVisited.Add(asset))
            {
                return;
            }

            if (asset.spriteCharacterTable != null)
            {
                for (int i = 0; i < asset.spriteCharacterTable.Count; i++)
                {
                    TMP_SpriteCharacter ch = asset.spriteCharacterTable[i];
                    if (ch == null || string.IsNullOrEmpty(ch.name))
                    {
                        continue;
                    }

                    if (isRoot)
                    {
                        record.DirectSpriteCount++;
                    }

                    record.ExactSpriteNames.Add(ch.name);
                    if (!record.CaseInsensitiveLookup.ContainsKey(ch.name))
                    {
                        record.CaseInsensitiveLookup.Add(ch.name, ch.name);
                    }
                }
            }

            if (asset.fallbackSpriteAssets != null)
            {
                for (int i = 0; i < asset.fallbackSpriteAssets.Count; i++)
                {
                    CollectSpritesRecursive(asset.fallbackSpriteAssets[i], isRoot: false, chainVisited, record);
                }
            }
        }

        private static void AddIssue(
            ValidationResult result,
            IssueSeverity severity,
            string category,
            string table,
            string language,
            int lineNumber,
            string keyOrIndex,
            string message)
        {
            result.Issues.Add(new ValidationIssue
            {
                Severity = severity,
                Category = category,
                Table = table,
                Language = language,
                LineNumber = lineNumber,
                KeyOrIndex = keyOrIndex,
                Message = message
            });
        }

        private static string BuildValidationReportMarkdown(ValidationResult result)
        {
            List<ValidationIssue> errors = result.Issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
            List<ValidationIssue> warnings = result.Issues.Where(i => i.Severity == IssueSeverity.Warning).ToList();
            int emptyCellWarnings = warnings.Count(w => string.Equals(w.Category, "EmptyCell", StringComparison.Ordinal));
            int otherWarnings = warnings.Count - emptyCellWarnings;

            StringBuilder sb = new StringBuilder(8192);
            sb.Append("# Localization Validation Report\n\n");
            sb.Append("## 1. 요약 (Summary)\n\n");
            sb.Append("| 항목 | 결과 |\n");
            sb.Append("|---|---|\n");
            sb.Append($"| **전체 판정** | **{(result.Passed ? "PASS (구조 오류 0건)" : "FAIL")}** |\n");
            sb.Append($"| **통합 원본 경로** | `{LocalizationPipelinePaths.SourceStringTextAssetPath}`, `{LocalizationPipelinePaths.SourceDialogTextAssetPath}` |\n");
            sb.Append($"| **언어 설정 파일** | `{LocalizationPipelinePaths.LanguageConfigAssetPath}` ({result.LanguageSummaries.Count}개 언어) |\n");
            sb.Append($"| **StringText 행 수** | {result.SourceStringRowCount}행 |\n");
            sb.Append($"| **DialogText 행 수** | {result.SourceDialogRowCount}행 |\n");
            sb.Append($"| **Error 합계** | **{errors.Count}건** |\n");
            sb.Append($"| **Warning 합계** | **{warnings.Count}건** (빈 셀: {emptyCellWarnings}셀 / {result.EmptyCellRowCount}행, 기타: {otherWarnings}건) |\n");
            sb.Append($"| **검사된 `<sprite name=\"...\">` 태그** | {result.TotalSpriteNameReferences}건 (프로젝트 `TMP_SpriteAsset` {result.DiscoveredSpriteAssets.Count}개 대조) |\n\n");

            sb.Append("## 2. 언어별 산출물 1:1 검증 현황\n\n");
            sb.Append("| ID | Code | DisplayName | Font | Enabled | StringText 행 | StringText 1:1 | DialogText 행 | DialogText 1:1 | 빈 셀 (String / Dialog) |\n");
            sb.Append("|---:|---|---|---|---:|---:|---|---:|---|---|\n");
            for (int i = 0; i < result.LanguageSummaries.Count; i++)
            {
                LanguageSummary s = result.LanguageSummaries[i];
                string strRows = s.ExportedStringRows >= 0 ? s.ExportedStringRows.ToString(CultureInfo.InvariantCulture) : "N/A";
                string dlgRows = s.ExportedDialogRows >= 0 ? s.ExportedDialogRows.ToString(CultureInfo.InvariantCulture) : "N/A";
                string strMatch = s.StringTableMatched ? "PASS" : "FAIL";
                string dlgMatch = s.DialogTableMatched ? "PASS" : "FAIL";
                sb.Append($"| {s.Config.Id} | `{s.Config.Code}` | {LocalizationFileIO.EscapeMarkdownCell(s.Config.DisplayName)} | `{s.Config.Font}` | {(s.Config.Enabled ? "1" : "0")} | {strRows} | {strMatch} | {dlgRows} | {dlgMatch} | {s.EmptyStringCells} / {s.EmptyDialogCells} |\n");
            }
            sb.Append("\n");

            sb.Append("## 3. 프로젝트 `TMP_SpriteAsset` 검사 대상\n\n");
            if (result.DiscoveredSpriteAssets.Count == 0)
            {
                sb.Append("- 발견된 `TMP_SpriteAsset` 없음\n\n");
            }
            else
            {
                sb.Append("| 에셋 이름 | 에셋 경로 | 직접 등록 스프라이트 수 | 폴백 포함 고유 스프라이트 수 |\n");
                sb.Append("|---|---|---:|---:|\n");
                for (int i = 0; i < result.DiscoveredSpriteAssets.Count; i++)
                {
                    SpriteAssetRecord asset = result.DiscoveredSpriteAssets[i];
                    sb.Append($"| `{LocalizationFileIO.EscapeMarkdownCell(asset.Name)}` | `{LocalizationFileIO.EscapeMarkdownCell(asset.AssetPath)}` | {asset.DirectSpriteCount} | {asset.ExactSpriteNames.Count} |\n");
                }
                sb.Append("\n");
            }

            sb.Append($"## 4. Error 상세 목록 ({errors.Count}건)\n\n");
            if (errors.Count == 0)
            {
                sb.Append("- 없음 (구조·중복·`EStringType`·1:1 일치·`<sprite>` 오류 0건)\n\n");
            }
            else
            {
                sb.Append("| # | Category | Table | Language | Line | Key / Index | Details |\n");
                sb.Append("|---:|---|---|---|---:|---|---|\n");
                for (int i = 0; i < errors.Count; i++)
                {
                    ValidationIssue e = errors[i];
                    string lineText = e.LineNumber > 0 ? e.LineNumber.ToString(CultureInfo.InvariantCulture) : "-";
                    sb.Append($"| {i + 1} | `{e.Category}` | `{e.Table}` | `{e.Language}` | {lineText} | `{LocalizationFileIO.EscapeMarkdownCell(e.KeyOrIndex)}` | {LocalizationFileIO.EscapeMarkdownCell(e.Message)} |\n");
                }
                sb.Append("\n");
            }

            sb.Append($"## 5. Warning 상세 목록 ({warnings.Count}건)\n\n");
            if (warnings.Count == 0)
            {
                sb.Append("- 없음\n");
            }
            else
            {
                sb.Append("| # | Category | Table | Language | Line | Key / Index | Details |\n");
                sb.Append("|---:|---|---|---|---:|---|---|\n");
                for (int i = 0; i < warnings.Count; i++)
                {
                    ValidationIssue w = warnings[i];
                    string lineText = w.LineNumber > 0 ? w.LineNumber.ToString(CultureInfo.InvariantCulture) : "-";
                    sb.Append($"| {i + 1} | `{w.Category}` | `{w.Table}` | `{w.Language}` | {lineText} | `{LocalizationFileIO.EscapeMarkdownCell(w.KeyOrIndex)}` | {LocalizationFileIO.EscapeMarkdownCell(w.Message)} |\n");
                }
            }

            return sb.ToString();
        }
    }
}
#endif

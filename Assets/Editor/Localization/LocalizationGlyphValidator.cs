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
    public static class LocalizationGlyphValidator
    {
        private const string MenuPath = "Tools/Localization/7. Validate Font Glyph Coverage";
        private const string ReportFileName = "Glyph_Coverage_Report.md";
        private const string FontsResourcesAssetRoot = "Assets/Resources/Localization/Fonts";

        // 크레딧(TXT_ENDING_2) 필수 한자: '刹'(U+5239), '那'(U+90A3)
        private static readonly int[] CreditRequiredCodePoints = { 0x5239, 0x90A3 };

        public enum GlyphResolutionStatus
        {
            Direct,
            Fallback,
            Missing,
            FontAssetMissing
        }

        public sealed class CharacterSourceMeta
        {
            public string FirstLanguage;
            public string Table;
            public string KeyOrIndex;
        }

        public sealed class MissingCharacterRecord
        {
            public int CodePoint;
            public string CharDisplay;
            public string CodePointHex;
            public string FirstLanguage;
            public string Table;
            public string KeyOrIndex;
        }

        public sealed class CreditGlyphCheckResult
        {
            public string FontKey;
            public string LanguagesLabel;
            public int CodePoint;
            public string CharDisplay;
            public string CodePointHex;
            public GlyphResolutionStatus Status;
        }

        public sealed class FontCoverageSummary
        {
            public string FontKey;
            public string FontAssetPath;
            public string CharacterFileAssetPath;
            public bool FontAssetLoaded;
            public bool CharacterFileLoaded;
            public bool IsLanguageNamesFont;
            public int TotalRequiredChars;
            public int DirectGlyphCount;
            public int FallbackGlyphCount;
            public readonly List<string> LanguageCodes = new List<string>();
            public readonly List<MissingCharacterRecord> MissingCharacters = new List<MissingCharacterRecord>();

            public int MissingCount => MissingCharacters.Count;
            public bool Passed => FontAssetLoaded && CharacterFileLoaded && MissingCount == 0;
        }

        public sealed class CoverageReport
        {
            public string ReportFullPath;
            public readonly List<FontCoverageSummary> FontSummaries = new List<FontCoverageSummary>();
            public readonly List<CreditGlyphCheckResult> CreditChecks = new List<CreditGlyphCheckResult>();
            public readonly List<string> Errors = new List<string>();

            public int TotalMissingCharacters => FontSummaries.Sum(s => s.MissingCount);
            public bool AllFontsLoaded => FontSummaries.Count > 0 && FontSummaries.All(s => s.FontAssetLoaded && s.CharacterFileLoaded);
            public bool AllCreditsCovered => CreditChecks.Count > 0 &&
                                             CreditChecks.All(c => c.Status == GlyphResolutionStatus.Direct || c.Status == GlyphResolutionStatus.Fallback);
            public bool Passed => Errors.Count == 0 && AllFontsLoaded && TotalMissingCharacters == 0 && AllCreditsCovered;
        }

        [NCCommand("loc.coverage", "Localization", "누락 글리프 검사", NCTab.Routine, NCAction.Report,
            "추출한 문자 집합과 실제 폰트를 대조해 누락 보고서를 갱신합니다.", 40, Legacy = MenuPath)]
        public static void ValidateFontGlyphCoverageMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LocalizationGlyphValidator] Play Mode에서는 실행할 수 없습니다. Edit Mode에서 다시 실행하세요.");
                return;
            }

            string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
            CoverageReport report = RunValidation(projectRoot, LoadUnityFontAsset, ResolveUnityGlyphStatus);

            StringBuilder logSb = new StringBuilder();
            logSb.AppendLine(report.Passed
                ? "[LocalizationGlyphValidator] 글리프 커버리지 검증 통과 (Missing 0건)."
                : "[LocalizationGlyphValidator] 글리프 커버리지 검증 실패 (누락 폰트 또는 Missing 글리프 존재).");

            for (int i = 0; i < report.FontSummaries.Count; i++)
            {
                FontCoverageSummary s = report.FontSummaries[i];
                string status = !s.FontAssetLoaded
                    ? "FONT_MISSING"
                    : (!s.CharacterFileLoaded ? "CHAR_FILE_MISSING" : (s.MissingCount == 0 ? "PASS" : $"MISSING({s.MissingCount})"));
                logSb.AppendLine(
                    $"  - {s.FontKey} [{string.Join(", ", s.LanguageCodes)}]: " +
                    $"Total={s.TotalRequiredChars}, Direct={s.DirectGlyphCount}, Fallback={s.FallbackGlyphCount}, Missing={s.MissingCount} → {status}");
            }

            if (report.CreditChecks.Count > 0)
            {
                string creditLine = string.Join(
                    ", ",
                    report.CreditChecks
                        .GroupBy(c => c.FontKey)
                        .Select(g =>
                        {
                            bool ok = g.All(x => x.Status == GlyphResolutionStatus.Direct || x.Status == GlyphResolutionStatus.Fallback);
                            return $"{g.Key}={(ok ? "OK" : "FAIL")}";
                        }));
                logSb.AppendLine($"  - 크레딧 '刹那'(U+5239, U+90A3) 검사: {creditLine}");
            }

            logSb.AppendLine($"  - 리포트: {report.ReportFullPath}");

            if (report.Passed)
            {
                Debug.Log(logSb.ToString());
            }
            else
            {
                Debug.LogError(logSb.ToString());
            }
        }

        public static CoverageReport RunValidation(
            string projectRoot,
            Func<string, TMP_FontAsset> fontAssetLoader,
            Func<TMP_FontAsset, uint, GlyphResolutionStatus> glyphResolver)
        {
            CoverageReport report = new CoverageReport();

            // 1. LanguageConfig.csv 로드 (Enabled == 1 언어 + Silver_LangNames 대상)
            if (!LanguageConfigLoader.TryLoad(projectRoot, out List<LanguageConfigEntry> languages, report.Errors))
            {
                WriteReportFile(projectRoot, report);
                return report;
            }

            List<string> orderedEnabledFontKeys = new List<string>();
            Dictionary<string, List<string>> languagesByFontKey = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            List<string> allLanguageCodes = new List<string>(languages.Count);

            for (int i = 0; i < languages.Count; i++)
            {
                LanguageConfigEntry entry = languages[i];
                allLanguageCodes.Add(entry.Code);
                if (!entry.Enabled)
                {
                    continue;
                }

                if (!languagesByFontKey.TryGetValue(entry.Font, out List<string> codes))
                {
                    codes = new List<string>();
                    languagesByFontKey.Add(entry.Font, codes);
                    orderedEnabledFontKeys.Add(entry.Font);
                }

                codes.Add(entry.Code);
            }

            // 2. Character_Sources_Report.csv 로드 (최초 출처 키 조회용)
            string sourcesCsvFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.GetCharacterSourcesReportRelativePath());
            Dictionary<(string FontKey, int CodePoint), CharacterSourceMeta> sourceLookup =
                LoadCharacterSourcesLookup(sourcesCsvFullPath);

            // 3. 활성 언어 폰트 + Silver_LangNames 검사 목록 구성
            List<(string FontKey, List<string> Codes, bool IsLangNames)> targets =
                new List<(string, List<string>, bool)>(orderedEnabledFontKeys.Count + 1);

            for (int i = 0; i < orderedEnabledFontKeys.Count; i++)
            {
                string fk = orderedEnabledFontKeys[i];
                targets.Add((fk, languagesByFontKey[fk], false));
            }

            string langNamesKey = LocalizationPipelinePaths.LangNamesFontKey;
            if (!languagesByFontKey.ContainsKey(langNamesKey))
            {
                targets.Add((langNamesKey, allLanguageCodes, true));
            }

            // 4. 각 폰트별 UTF-32 코드 포인트 커버리지 검증
            for (int t = 0; t < targets.Count; t++)
            {
                string fontKey = targets[t].FontKey;
                List<string> codes = targets[t].Codes;
                bool isLangNames = targets[t].IsLangNames;

                string fontAssetPath = FontsResourcesAssetRoot + "/" + fontKey + ".asset";
                string charFileAssetPath = LocalizationPipelinePaths.GetCharactersFileAssetPath(fontKey);
                string charFileFullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, charFileAssetPath);

                FontCoverageSummary summary = new FontCoverageSummary
                {
                    FontKey = fontKey,
                    FontAssetPath = fontAssetPath,
                    CharacterFileAssetPath = charFileAssetPath,
                    IsLanguageNamesFont = isLangNames
                };
                summary.LanguageCodes.AddRange(codes);

                TMP_FontAsset fontAsset = fontAssetLoader != null ? fontAssetLoader(fontAssetPath) : null;
                summary.FontAssetLoaded = fontAsset != null;

                List<int> requiredCodePoints = ReadUniqueUtf32CodePoints(charFileFullPath, out bool charFileLoaded, out string charReadError);
                summary.CharacterFileLoaded = charFileLoaded;
                summary.TotalRequiredChars = requiredCodePoints.Count;

                if (!charFileLoaded)
                {
                    report.Errors.Add($"[{fontKey}] 문자 목록 파일 로드 실패 ({charFileAssetPath}): {charReadError}");
                }

                if (!summary.FontAssetLoaded)
                {
                    report.Errors.Add($"[{fontKey}] 폰트 에셋을 찾을 수 없습니다: '{fontAssetPath}'");
                }

                if (summary.FontAssetLoaded && summary.CharacterFileLoaded)
                {
                    for (int c = 0; c < requiredCodePoints.Count; c++)
                    {
                        int cp = requiredCodePoints[c];
                        GlyphResolutionStatus res = glyphResolver(fontAsset, (uint)cp);

                        if (res == GlyphResolutionStatus.Direct)
                        {
                            summary.DirectGlyphCount++;
                        }
                        else if (res == GlyphResolutionStatus.Fallback)
                        {
                            summary.FallbackGlyphCount++;
                        }
                        else
                        {
                            sourceLookup.TryGetValue((fontKey, cp), out CharacterSourceMeta meta);
                            summary.MissingCharacters.Add(new MissingCharacterRecord
                            {
                                CodePoint = cp,
                                CharDisplay = char.ConvertFromUtf32(cp),
                                CodePointHex = string.Format(CultureInfo.InvariantCulture, "U+{0:X4}", cp),
                                FirstLanguage = meta != null ? meta.FirstLanguage : "-",
                                Table = meta != null ? meta.Table : "-",
                                KeyOrIndex = meta != null ? meta.KeyOrIndex : "(Character_Sources_Report 미등록)"
                            });
                        }
                    }
                }

                report.FontSummaries.Add(summary);

                // 크레딧 필수 한자 '刹那' 별도 검증 (드롭다운 전용 Silver_LangNames 제외, 모든 활성 언어 폰트 대상)
                if (!isLangNames)
                {
                    string langLabel = string.Join(", ", codes);
                    for (int k = 0; k < CreditRequiredCodePoints.Length; k++)
                    {
                        int creditCp = CreditRequiredCodePoints[k];
                        GlyphResolutionStatus creditStatus = summary.FontAssetLoaded
                            ? glyphResolver(fontAsset, (uint)creditCp)
                            : GlyphResolutionStatus.FontAssetMissing;

                        report.CreditChecks.Add(new CreditGlyphCheckResult
                        {
                            FontKey = fontKey,
                            LanguagesLabel = langLabel,
                            CodePoint = creditCp,
                            CharDisplay = char.ConvertFromUtf32(creditCp),
                            CodePointHex = string.Format(CultureInfo.InvariantCulture, "U+{0:X4}", creditCp),
                            Status = creditStatus
                        });
                    }
                }
            }

            WriteReportFile(projectRoot, report);
            return report;
        }

        private static TMP_FontAsset LoadUnityFontAsset(string assetPath)
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fontAsset != null && fontAsset.characterLookupTable == null)
            {
                fontAsset.ReadFontAssetDefinition();
            }

            return fontAsset;
        }

        private static GlyphResolutionStatus ResolveUnityGlyphStatus(TMP_FontAsset fontAsset, uint unicode)
        {
            if (fontAsset == null)
            {
                return GlyphResolutionStatus.FontAssetMissing;
            }

            // 1. 주 폰트 에셋 자체에 직접 포함된 글리프 검사
            TMP_Character direct = TMP_FontAssetUtilities.GetCharacterFromFontAsset(
                unicode,
                fontAsset,
                includeFallbacks: false,
                FontStyles.Normal,
                FontWeight.Regular,
                out _);

            if (direct != null)
            {
                return GlyphResolutionStatus.Direct;
            }

            // 2. 폰트 로컬 fallbackFontAssetTable 검사
            if (fontAsset.fallbackFontAssetTable != null && fontAsset.fallbackFontAssetTable.Count > 0)
            {
                TMP_Character localFallback = TMP_FontAssetUtilities.GetCharacterFromFontAssets(
                    unicode,
                    fontAsset,
                    fontAsset.fallbackFontAssetTable,
                    includeFallbacks: true,
                    FontStyles.Normal,
                    FontWeight.Regular,
                    out _);

                if (localFallback != null)
                {
                    return GlyphResolutionStatus.Fallback;
                }
            }

            // 3. TMP_Settings 전역 폴백 테이블 검사
            List<TMP_FontAsset> globalFallbacks = TMP_Settings.fallbackFontAssets;
            if (globalFallbacks != null && globalFallbacks.Count > 0)
            {
                TMP_Character globalFallback = TMP_FontAssetUtilities.GetCharacterFromFontAssets(
                    unicode,
                    fontAsset,
                    globalFallbacks,
                    includeFallbacks: true,
                    FontStyles.Normal,
                    FontWeight.Regular,
                    out _);

                if (globalFallback != null)
                {
                    return GlyphResolutionStatus.Fallback;
                }
            }

            return GlyphResolutionStatus.Missing;
        }

        public static List<int> ReadUniqueUtf32CodePoints(string fullPath, out bool loaded, out string error)
        {
            List<int> codePoints = new List<int>();
            loaded = false;
            error = null;

            if (!LocalizationFileIO.TryReadUtf8TextStripBom(
                    fullPath,
                    out string text,
                    out _,
                    out _,
                    out _,
                    out error))
            {
                return codePoints;
            }

            loaded = true;
            HashSet<int> seen = new HashSet<int>();

            for (int i = 0; i < text.Length; i++)
            {
                int cp;
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        cp = char.ConvertToUtf32(c, text[i + 1]);
                        i++;
                    }
                    else
                    {
                        continue;
                    }
                }
                else if (char.IsLowSurrogate(c))
                {
                    continue;
                }
                else
                {
                    cp = c;
                }

                if (cp < 0x20 || cp == 0x7F || (cp >= 0x80 && cp <= 0x9F) || cp == 0xFEFF)
                {
                    continue;
                }

                if (seen.Add(cp))
                {
                    codePoints.Add(cp);
                }
            }

            return codePoints;
        }

        public static Dictionary<(string FontKey, int CodePoint), CharacterSourceMeta> LoadCharacterSourcesLookup(string csvFullPath)
        {
            Dictionary<(string, int), CharacterSourceMeta> map =
                new Dictionary<(string, int), CharacterSourceMeta>();

            if (!File.Exists(csvFullPath))
            {
                return map;
            }

            if (!LocalizationFileIO.TryReadUtf8TextStripBom(csvFullPath, out string text, out _, out _, out _, out _))
            {
                return map;
            }

            string[] lines = text.Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (string.IsNullOrEmpty(line))
                {
                    continue;
                }

                List<string> cols = ParseStandardCsvLine(line);
                if (cols.Count < 6)
                {
                    continue;
                }

                string fontKey = cols[0];
                string codePointHex = cols[2];
                if (!TryParseCodePointHex(codePointHex, out int cp))
                {
                    continue;
                }

                (string, int) key = (fontKey, cp);
                if (!map.ContainsKey(key))
                {
                    map.Add(key, new CharacterSourceMeta
                    {
                        FirstLanguage = cols[3],
                        Table = cols[4],
                        KeyOrIndex = cols[5]
                    });
                }
            }

            return map;
        }

        public static List<string> ParseStandardCsvLine(string line)
        {
            List<string> fields = new List<string>(6);
            if (line == null)
            {
                return fields;
            }

            int i = 0;
            int len = line.Length;

            while (i <= len)
            {
                if (i == len)
                {
                    fields.Add(string.Empty);
                    break;
                }

                if (line[i] == '"')
                {
                    i++;
                    StringBuilder sb = new StringBuilder();
                    while (i < len)
                    {
                        if (line[i] == '"')
                        {
                            if (i + 1 < len && line[i + 1] == '"')
                            {
                                sb.Append('"');
                                i += 2;
                            }
                            else
                            {
                                i++;
                                break;
                            }
                        }
                        else
                        {
                            sb.Append(line[i]);
                            i++;
                        }
                    }

                    fields.Add(sb.ToString());
                    if (i < len && line[i] == ',')
                    {
                        i++;
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    int start = i;
                    while (i < len && line[i] != ',')
                    {
                        i++;
                    }

                    fields.Add(line.Substring(start, i - start));
                    if (i < len && line[i] == ',')
                    {
                        i++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            return fields;
        }

        private static bool TryParseCodePointHex(string codePointHex, out int codePoint)
        {
            codePoint = 0;
            if (string.IsNullOrWhiteSpace(codePointHex))
            {
                return false;
            }

            string trimmed = codePointHex.Trim();
            if (trimmed.StartsWith("U+", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(2);
            }

            return int.TryParse(trimmed, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out codePoint);
        }

        private static void WriteReportFile(string projectRoot, CoverageReport report)
        {
            string reportRelPath = LocalizationPipelinePaths.DocsLocalizationRelativeDir + "/" + ReportFileName;
            string reportFullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, reportRelPath);
            report.ReportFullPath = reportFullPath;

            string markdown = BuildReportMarkdown(report);
            LocalizationFileIO.WriteUtf8NoBomIfChanged(reportFullPath, markdown, normalizeLineEndingsToLf: true);
        }

        private static string BuildReportMarkdown(CoverageReport report)
        {
            StringBuilder sb = new StringBuilder(8192);
            sb.Append("# Phase 4: Font Glyph Coverage Report\n\n");

            sb.Append("## 1. 요약 (Summary)\n\n");
            sb.Append("| 항목 | 결과 |\n");
            sb.Append("|---|---|\n");
            sb.Append($"| **전체 판정** | **{(report.Passed ? "PASS (Missing 0건)" : "FAIL")}** |\n");
            sb.Append($"| **검사 대상 폰트 수** | `{report.FontSummaries.Count}`개 (활성 언어 폰트 + `Silver_LangNames`) |\n");
            sb.Append($"| **총 미표시(Missing) 문자 수** | **`{report.TotalMissingCharacters}`건** |\n");
            sb.Append($"| **크레딧 `刹那` (`U+5239`, `U+90A3`) 검증** | **{(report.AllCreditsCovered ? "PASS" : "FAIL")}** |\n\n");

            sb.Append("## 2. 폰트별 글리프 커버리지 현황\n\n");
            sb.Append("| FontKey | Languages | Font Asset | 전체 문자 수 | 직접 포함 글리프 | 폴백 해결 글리프 | 미표시(Missing) | 판정 |\n");
            sb.Append("|---|---|---|---:|---:|---:|---:|---|\n");
            for (int i = 0; i < report.FontSummaries.Count; i++)
            {
                FontCoverageSummary s = report.FontSummaries[i];
                string assetStatus = s.FontAssetLoaded ? $"`{s.FontAssetPath}`" : $"**MISSING** (`{s.FontAssetPath}`)";
                string verdict = s.Passed ? "PASS" : "FAIL";
                sb.Append(
                    $"| `{s.FontKey}` | `{string.Join(", ", s.LanguageCodes)}` | {assetStatus} | " +
                    $"{s.TotalRequiredChars} | {s.DirectGlyphCount} | {s.FallbackGlyphCount} | **{s.MissingCount}** | **{verdict}** |\n");
            }
            sb.Append("\n");

            sb.Append("## 3. 크레딧 필수 한자 `刹那` (`U+5239`, `U+90A3`) 별도 검증\n\n");
            if (report.CreditChecks.Count == 0)
            {
                sb.Append("- 검사 대상 활성 언어 폰트 없음\n\n");
            }
            else
            {
                sb.Append("| FontKey | Languages | 문자 | 코드 포인트 | 해결 상태 | 판정 |\n");
                sb.Append("|---|---|---|---|---|---|\n");
                for (int i = 0; i < report.CreditChecks.Count; i++)
                {
                    CreditGlyphCheckResult c = report.CreditChecks[i];
                    bool ok = c.Status == GlyphResolutionStatus.Direct || c.Status == GlyphResolutionStatus.Fallback;
                    sb.Append($"| `{c.FontKey}` | `{c.LanguagesLabel}` | `{c.CharDisplay}` | `{c.CodePointHex}` | `{c.Status}` | **{(ok ? "PASS" : "FAIL")}** |\n");
                }
                sb.Append("\n");
            }

            sb.Append($"## 4. 미표시(Missing) 문자 상세 목록 ({report.TotalMissingCharacters}건)\n\n");
            if (report.TotalMissingCharacters == 0)
            {
                sb.Append("- 없음 (모든 필수 문자 출력 가능)\n");
            }
            else
            {
                sb.Append("| # | FontKey | 문자 | 코드 포인트 | FirstLanguage | Table | KeyOrIndex |\n");
                sb.Append("|---:|---|---|---|---|---|---|\n");
                int idx = 0;
                for (int i = 0; i < report.FontSummaries.Count; i++)
                {
                    FontCoverageSummary s = report.FontSummaries[i];
                    for (int m = 0; m < s.MissingCharacters.Count; m++)
                    {
                        idx++;
                        MissingCharacterRecord rec = s.MissingCharacters[m];
                        string charCell = rec.CodePoint == 0x20 ? "(Space)" : LocalizationFileIO.EscapeMarkdownCell(rec.CharDisplay);
                        sb.Append(
                            $"| {idx} | `{s.FontKey}` | `{charCell}` | `{rec.CodePointHex}` | " +
                            $"`{LocalizationFileIO.EscapeMarkdownCell(rec.FirstLanguage)}` | " +
                            $"`{LocalizationFileIO.EscapeMarkdownCell(rec.Table)}` | " +
                            $"`{LocalizationFileIO.EscapeMarkdownCell(rec.KeyOrIndex)}` |\n");
                    }
                }
            }

            if (report.Errors.Count > 0)
            {
                sb.Append($"\n## 5. 실행 오류 ({report.Errors.Count}건)\n\n");
                for (int i = 0; i < report.Errors.Count; i++)
                {
                    sb.Append($"- {report.Errors[i]}\n");
                }
            }

            return sb.ToString();
        }
    }
}
#endif

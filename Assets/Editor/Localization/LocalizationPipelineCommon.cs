#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NightCastle.Editor.Localization
{
    /// <summary>
    /// Phase 1 로컬라이제이션 파이프라인 경로 상수.
    /// Phase 5에서 통합 원본 CSV를 Assets/Localization/Source/로 이관할 때
    /// SourceDirectoryAssetPath 상수만 변경하면 Exporter/Validator가 일괄 반영된다.
    /// </summary>
    public static class LocalizationPipelinePaths
    {
        // Phase 5 이관 시 "Assets/Localization/Source"로 변경
        public const string SourceDirectoryAssetPath = "Assets/Resources";
        public const string SourceStringTextFileName = "StringText.csv";
        public const string SourceDialogTextFileName = "DialogText.csv";

        public const string SourceStringTextAssetPath = SourceDirectoryAssetPath + "/" + SourceStringTextFileName;
        public const string SourceDialogTextAssetPath = SourceDirectoryAssetPath + "/" + SourceDialogTextFileName;

        public const string LanguageConfigAssetPath = "Assets/Resources/Localization/LanguageConfig.csv";
        public const string OutputLocalizationRootAssetPath = "Assets/Resources/Localization";
        public const string OutputCharactersRootAssetPath = "Assets/Localization/Characters";

        public const string DocsLocalizationRelativeDir = "Docs/Localization";
        public const string ValidationReportFileName = "Validation_Report.md";
        public const string CharacterSourcesReportFileName = "Character_Sources_Report.csv";

        public const string LangNamesFontKey = "Silver_LangNames";

        public static string GetProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        public static string ToFullPath(string projectRoot, string relativePath)
        {
            string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
            return Path.GetFullPath(Path.Combine(projectRoot, normalized));
        }

        public static string GetPerLanguageStringTextAssetPath(string languageCode)
        {
            return OutputLocalizationRootAssetPath + "/" + languageCode + "/StringText.csv";
        }

        public static string GetPerLanguageDialogTextAssetPath(string languageCode)
        {
            return OutputLocalizationRootAssetPath + "/" + languageCode + "/DialogText.csv";
        }

        public static string GetCharactersFileAssetPath(string fontKey)
        {
            return OutputCharactersRootAssetPath + "/Characters_" + fontKey + ".txt";
        }

        public static string GetValidationReportRelativePath()
        {
            return DocsLocalizationRelativeDir + "/" + ValidationReportFileName;
        }

        public static string GetCharacterSourcesReportRelativePath()
        {
            return DocsLocalizationRelativeDir + "/" + CharacterSourcesReportFileName;
        }
    }

    public sealed class LanguageConfigEntry
    {
        public int Id;
        public string Code;
        public string DisplayName;
        public string Font;
        public bool Enabled;
        public int LineNumber;
    }

    public sealed class PipeTableRow
    {
        public int LineNumber;
        public string[] Cells;

        public PipeTableRow(int lineNumber, string[] cells)
        {
            LineNumber = lineNumber;
            Cells = cells;
        }
    }

    public sealed class PipeTable
    {
        public string SourceLabel;
        public string[] Headers;
        public Dictionary<string, int> HeaderIndices;
        public List<PipeTableRow> Rows;
        public bool HadBom;
        public bool HasCrLf;
        public bool HasLoneCr;

        public int GetColumnIndex(string headerName)
        {
            if (HeaderIndices != null && HeaderIndices.TryGetValue(headerName, out int index))
            {
                return index;
            }
            return -1;
        }
    }

    public static class LocalizationFileIO
    {
        public static readonly UTF8Encoding Utf8NoBom =
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        public static bool TryReadUtf8TextStripBom(
            string fullPath,
            out string text,
            out bool hadBom,
            out bool hasCrLf,
            out bool hasLoneCr,
            out string error)
        {
            text = null;
            hadBom = false;
            hasCrLf = false;
            hasLoneCr = false;
            error = null;

            if (!File.Exists(fullPath))
            {
                error = $"파일을 찾을 수 없습니다: {fullPath}";
                return false;
            }

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(fullPath);
            }
            catch (Exception ex)
            {
                error = $"파일 읽기 실패 ({fullPath}): {ex.Message}";
                return false;
            }

            int offset = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                hadBom = true;
                offset = 3;
            }

            try
            {
                text = Utf8NoBom.GetString(bytes, offset, bytes.Length - offset);
            }
            catch (DecoderFallbackException ex)
            {
                error = $"유효하지 않은 UTF-8 바이트 시퀀스가 포함되어 있습니다 ({fullPath}): {ex.Message}";
                return false;
            }

            // BOM이 텍스트 내부 선두 문자로 중복 존재할 경우 방어적으로 제거
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                hadBom = true;
                text = text.Substring(1);
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        hasCrLf = true;
                        i++;
                    }
                    else
                    {
                        hasLoneCr = true;
                    }
                }
            }

            return true;
        }

        public static bool WriteUtf8NoBomIfChanged(string fullPath, string content, bool normalizeLineEndingsToLf = true)
        {
            string normalized = content ?? string.Empty;
            if (normalizeLineEndingsToLf)
            {
                normalized = normalized.Replace("\r\n", "\n").Replace("\r", "\n");
            }

            byte[] targetBytes = Utf8NoBom.GetBytes(normalized);

            if (File.Exists(fullPath))
            {
                byte[] existingBytes = File.ReadAllBytes(fullPath);
                if (BytesEqual(existingBytes, targetBytes))
                {
                    return false;
                }
            }

            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(fullPath, targetBytes);
            return true;
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        public static string EscapeStandardCsvField(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            bool needsQuotes = false;
            if (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[value.Length - 1])))
            {
                needsQuotes = true;
            }
            else
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c == ',' || c == '"' || c == '\n' || c == '\r')
                    {
                        needsQuotes = true;
                        break;
                    }
                }
            }

            if (!needsQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public static string EscapeMarkdownCell(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value
                .Replace("\\", "\\\\")
                .Replace("|", "\\|")
                .Replace("\r\n", "\\n")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r");
        }
    }

    public static class PipeTableParser
    {
        public static bool TryParseFile(
            string fullPath,
            string sourceLabel,
            out PipeTable table,
            List<string> errors)
        {
            table = null;

            if (!LocalizationFileIO.TryReadUtf8TextStripBom(
                    fullPath,
                    out string text,
                    out bool hadBom,
                    out bool hasCrLf,
                    out bool hasLoneCr,
                    out string readError))
            {
                errors.Add($"[{sourceLabel}] {readError}");
                return false;
            }

            return TryParseText(text, sourceLabel, hadBom, hasCrLf, hasLoneCr, out table, errors);
        }

        public static bool TryParseText(
            string text,
            string sourceLabel,
            bool hadBom,
            bool hasCrLf,
            bool hasLoneCr,
            out PipeTable table,
            List<string> errors)
        {
            table = null;
            int initialErrorCount = errors.Count;

            if (string.IsNullOrEmpty(text))
            {
                errors.Add($"[{sourceLabel}] 파일 내용이 비어 있습니다.");
                return false;
            }

            if (text[0] == '\uFEFF')
            {
                hadBom = true;
                text = text.Substring(1);
            }

            string[] rawLines = text.Split('\n');

            // 파일 끝 빈 줄(trailing empty lines) 무시
            int lastNonEmptyIndex = rawLines.Length - 1;
            while (lastNonEmptyIndex >= 0 && StripSingleTrailingCr(rawLines[lastNonEmptyIndex]).Length == 0)
            {
                lastNonEmptyIndex--;
            }

            if (lastNonEmptyIndex < 0)
            {
                errors.Add($"[{sourceLabel}] 헤더 행이 존재하지 않습니다.");
                return false;
            }

            string headerLine = StripSingleTrailingCr(rawLines[0]);
            if (headerLine.IndexOf('\r') >= 0)
            {
                errors.Add($"[{sourceLabel}:L1] 헤더 행 내부에 비정상 개행 문자(단독 CR `\\r`)가 발견되었습니다.");
                return false;
            }

            string[] rawHeaders = headerLine.Split('|');
            if (rawHeaders.Length == 0)
            {
                errors.Add($"[{sourceLabel}:L1] 헤더 열이 비어 있습니다.");
                return false;
            }

            string[] headers = new string[rawHeaders.Length];
            Dictionary<string, int> headerIndices = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rawHeaders.Length; i++)
            {
                string h = rawHeaders[i].Trim();
                headers[i] = h;
                if (string.IsNullOrEmpty(h))
                {
                    errors.Add($"[{sourceLabel}:L1] {i + 1}번째 헤더 이름이 비어 있습니다.");
                }
                else if (headerIndices.ContainsKey(h))
                {
                    errors.Add($"[{sourceLabel}:L1] 중복된 헤더 이름이 존재합니다: '{h}'");
                }
                else
                {
                    headerIndices.Add(h, i);
                }
            }

            int expectedColumnCount = headers.Length;
            int expectedPipeCount = expectedColumnCount - 1;
            List<PipeTableRow> rows = new List<PipeTableRow>(Math.Max(0, lastNonEmptyIndex));

            for (int i = 1; i <= lastNonEmptyIndex; i++)
            {
                int lineNumber = i + 1;
                string line = StripSingleTrailingCr(rawLines[i]);

                if (line.IndexOf('\r') >= 0)
                {
                    errors.Add(
                        $"[{sourceLabel}:L{lineNumber}] 셀 내부에 비정상 개행 문자(단독 CR `\\r`)가 발견되었습니다. " +
                        $"미리보기: \"{MakePreview(line)}\"");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    errors.Add(
                        $"[{sourceLabel}:L{lineNumber}] 데이터 행 사이에 비정상 빈 줄이 발견되었습니다 " +
                        $"(셀 내부 실제 줄바꿈 또는 잘못된 빈 행 가능성).");
                    continue;
                }

                string[] cells = line.Split('|');
                if (cells.Length != expectedColumnCount)
                {
                    int actualPipeCount = cells.Length - 1;
                    string hint = cells.Length < expectedColumnCount
                        ? "셀 내부 비정상 줄바꿈 또는 열 누락 가능성"
                        : "셀 내부 비정상 파이프('|') 포함 또는 열 초과 가능성";
                    errors.Add(
                        $"[{sourceLabel}:L{lineNumber}] 파이프('|') 개수 불일치 " +
                        $"(기대: {expectedPipeCount}개/{expectedColumnCount}열, 실제: {actualPipeCount}개/{cells.Length}열 — {hint}). " +
                        $"미리보기: \"{MakePreview(line)}\"");
                    continue;
                }

                rows.Add(new PipeTableRow(lineNumber, cells));
            }

            table = new PipeTable
            {
                SourceLabel = sourceLabel,
                Headers = headers,
                HeaderIndices = headerIndices,
                Rows = rows,
                HadBom = hadBom,
                HasCrLf = hasCrLf,
                HasLoneCr = hasLoneCr
            };

            return errors.Count == initialErrorCount;
        }

        private static string StripSingleTrailingCr(string line)
        {
            if (!string.IsNullOrEmpty(line) && line[line.Length - 1] == '\r')
            {
                return line.Substring(0, line.Length - 1);
            }
            return line;
        }

        private static string MakePreview(string line, int maxLength = 80)
        {
            if (string.IsNullOrEmpty(line))
            {
                return string.Empty;
            }

            string sanitized = line.Replace("\r", "\\r").Replace("\n", "\\n");
            if (sanitized.Length <= maxLength)
            {
                return sanitized;
            }

            return sanitized.Substring(0, maxLength) + "...";
        }
    }

    public static class LanguageConfigLoader
    {
        public static bool TryLoad(
            string projectRoot,
            out List<LanguageConfigEntry> entries,
            List<string> errors)
        {
            entries = new List<LanguageConfigEntry>();
            int initialErrorCount = errors.Count;

            string configFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.LanguageConfigAssetPath);

            if (!PipeTableParser.TryParseFile(
                    configFullPath,
                    LocalizationPipelinePaths.LanguageConfigAssetPath,
                    out PipeTable table,
                    errors))
            {
                return false;
            }

            int idCol = table.GetColumnIndex("ID");
            int codeCol = table.GetColumnIndex("Code");
            int displayNameCol = table.GetColumnIndex("DisplayName");
            int fontCol = table.GetColumnIndex("Font");
            int enabledCol = table.GetColumnIndex("Enabled");

            if (idCol < 0) errors.Add($"[{table.SourceLabel}:L1] 필수 헤더 'ID'가 누락되었습니다.");
            if (codeCol < 0) errors.Add($"[{table.SourceLabel}:L1] 필수 헤더 'Code'가 누락되었습니다.");
            if (displayNameCol < 0) errors.Add($"[{table.SourceLabel}:L1] 필수 헤더 'DisplayName'가 누락되었습니다.");
            if (fontCol < 0) errors.Add($"[{table.SourceLabel}:L1] 필수 헤더 'Font'가 누락되었습니다.");
            if (enabledCol < 0) errors.Add($"[{table.SourceLabel}:L1] 필수 헤더 'Enabled'가 누락되었습니다.");

            if (errors.Count > initialErrorCount)
            {
                return false;
            }

            HashSet<int> seenIds = new HashSet<int>();
            HashSet<string> seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < table.Rows.Count; i++)
            {
                PipeTableRow row = table.Rows[i];
                string idRaw = row.Cells[idCol].Trim();
                string code = row.Cells[codeCol].Trim();
                string displayName = row.Cells[displayNameCol];
                string font = row.Cells[fontCol].Trim();
                string enabledRaw = row.Cells[enabledCol].Trim();

                if (!int.TryParse(idRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) || id < 0)
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] 유효하지 않은 ID 값: '{idRaw}'");
                    continue;
                }

                if (!seenIds.Add(id))
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] 중복된 언어 ID: {id}");
                }

                if (string.IsNullOrEmpty(code) || !IsSafePathSegment(code))
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] 유효하지 않은 언어 Code: '{code}'");
                    continue;
                }

                if (!seenCodes.Add(code))
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] 중복된 언어 Code: '{code}'");
                }

                if (string.IsNullOrWhiteSpace(displayName))
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] DisplayName이 비어 있습니다 (Code={code}).");
                }

                if (string.IsNullOrEmpty(font) || !IsSafePathSegment(font))
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] 유효하지 않은 Font 키: '{font}' (Code={code}).");
                }

                bool enabled;
                if (enabledRaw == "1")
                {
                    enabled = true;
                }
                else if (enabledRaw == "0")
                {
                    enabled = false;
                }
                else
                {
                    errors.Add($"[{table.SourceLabel}:L{row.LineNumber}] Enabled 값은 '0' 또는 '1'이어야 합니다: '{enabledRaw}' (Code={code}).");
                    continue;
                }

                entries.Add(new LanguageConfigEntry
                {
                    Id = id,
                    Code = code,
                    DisplayName = displayName,
                    Font = font,
                    Enabled = enabled,
                    LineNumber = row.LineNumber
                });
            }

            if (entries.Count == 0 && errors.Count == initialErrorCount)
            {
                errors.Add($"[{table.SourceLabel}] 정의된 언어가 0건입니다.");
            }

            return errors.Count == initialErrorCount;
        }

        private static bool IsSafePathSegment(string segment)
        {
            if (string.IsNullOrEmpty(segment) || segment == "." || segment == "..")
            {
                return false;
            }

            for (int i = 0; i < segment.Length; i++)
            {
                char c = segment[i];
                if (c == '/' || c == '\\' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|')
                {
                    return false;
                }
            }

            return true;
        }
    }

    public sealed class SpriteTagReference
    {
        public string RawTag;
        public string AssetName;
        public string SpriteName;
        public bool HasNameAttribute;
    }

    /// <summary>
    /// Unity TextMeshPro(com.unity.ugui 2.0.0) 유효 리치 텍스트 태그 파서/제거기.
    /// - 유효한 TMP 태그만 제거하고 일반 본문의 '<', '>' 부등호는 보존한다.
    /// - <noparse>...</noparse> 내부 텍스트는 리터럴로 유지한다.
    /// - 단축 HEX 색상 태그(<#RGB>, <#RGBA>, <#RRGGBB>, <#RRGGBBAA>)를 지원한다.
    /// </summary>
    public static class TmpRichTextUtility
    {
        // 인자 없이 <tag> 또는 <tag/> 형태로만 유효한 태그
        private static readonly HashSet<string> NoAttributeOpenTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "b", "u", "s", "sub", "sup",
            "nobr", "noparse",
            "lowercase", "allcaps", "uppercase", "smallcaps",
            "liga", "frac",
            "page", "br", "cr", "zwsp", "zwj", "nbsp", "shy"
        };

        // 인자 없이도 유효하고 속성(=)도 허용하는 태그
        private static readonly HashSet<string> OptionalAttributeOpenTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "i", "table", "th", "tr", "td"
        };

        // 값(=...) 또는 속성이 필요한 태그
        private static readonly HashSet<string> ValueOrAttributeOpenTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "color", "alpha", "a", "size", "sprite", "mark", "style",
            "font", "font-weight", "material", "link",
            "pos", "voffset", "space", "align", "width", "gradient",
            "cspace", "mspace", "class",
            "indent", "line-indent", "margin", "margin-left", "margin-right", "line-height",
            "action", "scale", "rotate"
        };

        // 닫는 태그 </tag>로 유효한 태그
        private static readonly HashSet<string> CloseableTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "b", "i", "u", "s", "mark", "sub", "sup",
            "color", "alpha", "a", "size", "sprite",
            "nobr", "style", "font", "material", "link", "font-weight", "noparse",
            "pos", "voffset", "space", "page", "align", "width", "gradient",
            "cspace", "mspace", "indent", "line-indent", "margin", "line-height",
            "action", "scale", "rotate",
            "table", "th", "tr", "td",
            "lowercase", "allcaps", "uppercase", "smallcaps",
            "liga", "frac"
        };

        public static string StripValidTmpTags(string input)
        {
            if (string.IsNullOrEmpty(input) || input.IndexOf('<') < 0)
            {
                return input ?? string.Empty;
            }

            StringBuilder sb = new StringBuilder(input.Length);
            bool inNoParse = false;
            int i = 0;

            while (i < input.Length)
            {
                if (input[i] != '<')
                {
                    sb.Append(input[i]);
                    i++;
                    continue;
                }

                if (TryParseValidTag(input, i, out int tagEndExclusive, out string tagName, out bool isClosing, out _))
                {
                    if (inNoParse)
                    {
                        if (isClosing && string.Equals(tagName, "noparse", StringComparison.OrdinalIgnoreCase))
                        {
                            inNoParse = false;
                            i = tagEndExclusive;
                            continue;
                        }

                        // <noparse> 내부의 일반 태그는 리터럴 텍스트로 보존
                        sb.Append(input[i]);
                        i++;
                        continue;
                    }

                    if (!isClosing && string.Equals(tagName, "noparse", StringComparison.OrdinalIgnoreCase))
                    {
                        inNoParse = true;
                    }

                    i = tagEndExclusive;
                    continue;
                }

                // 유효한 TMP 태그가 아니므로 '<'를 일반 문자로 보존
                sb.Append(input[i]);
                i++;
            }

            return sb.ToString();
        }

        public static List<SpriteTagReference> ExtractSpriteTagReferences(string input)
        {
            List<SpriteTagReference> results = new List<SpriteTagReference>();
            if (string.IsNullOrEmpty(input) || input.IndexOf('<') < 0)
            {
                return results;
            }

            bool inNoParse = false;
            int i = 0;

            while (i < input.Length)
            {
                if (input[i] != '<')
                {
                    i++;
                    continue;
                }

                if (TryParseValidTag(input, i, out int tagEndExclusive, out string tagName, out bool isClosing, out string innerBody))
                {
                    if (inNoParse)
                    {
                        if (isClosing && string.Equals(tagName, "noparse", StringComparison.OrdinalIgnoreCase))
                        {
                            inNoParse = false;
                            i = tagEndExclusive;
                            continue;
                        }

                        i++;
                        continue;
                    }

                    if (!isClosing && string.Equals(tagName, "noparse", StringComparison.OrdinalIgnoreCase))
                    {
                        inNoParse = true;
                        i = tagEndExclusive;
                        continue;
                    }

                    if (!isClosing && string.Equals(tagName, "sprite", StringComparison.OrdinalIgnoreCase))
                    {
                        string rawTag = input.Substring(i, tagEndExclusive - i);
                        SpriteTagReference spriteRef = ParseSpriteTagAttributes(rawTag, innerBody);
                        results.Add(spriteRef);
                    }

                    i = tagEndExclusive;
                    continue;
                }

                i++;
            }

            return results;
        }

        private static bool TryParseValidTag(
            string text,
            int startIndex,
            out int endExclusive,
            out string tagName,
            out bool isClosing,
            out string innerBody)
        {
            endExclusive = startIndex;
            tagName = null;
            isClosing = false;
            innerBody = null;

            int len = text.Length;
            if (startIndex + 2 >= len || text[startIndex] != '<')
            {
                return false;
            }

            // 따옴표를 존중하면서 닫는 '>' 찾기 (따옴표 외부에 '<'가 나오면 태그 후보 무효)
            int closeIndex = -1;
            char quoteChar = '\0';
            for (int j = startIndex + 1; j < len; j++)
            {
                char c = text[j];
                if (quoteChar != '\0')
                {
                    if (c == quoteChar)
                    {
                        quoteChar = '\0';
                    }
                    continue;
                }

                if (c == '"' || c == '\'')
                {
                    quoteChar = c;
                }
                else if (c == '<')
                {
                    return false;
                }
                else if (c == '>')
                {
                    closeIndex = j;
                    break;
                }
            }

            if (closeIndex < 0 || quoteChar != '\0')
            {
                return false;
            }

            string content = text.Substring(startIndex + 1, closeIndex - startIndex - 1);
            if (content.Length == 0)
            {
                return false;
            }

            // 1. 단축 HEX 색상 태그: <#RGB>, <#RGBA>, <#RRGGBB>, <#RRGGBBAA>
            if (content[0] == '#')
            {
                int hexLen = content.Length - 1;
                if (hexLen != 3 && hexLen != 4 && hexLen != 6 && hexLen != 8)
                {
                    return false;
                }

                for (int k = 1; k < content.Length; k++)
                {
                    if (!IsAsciiHexDigit(content[k]))
                    {
                        return false;
                    }
                }

                endExclusive = closeIndex + 1;
                tagName = "#";
                isClosing = false;
                innerBody = content;
                return true;
            }

            // 2. 닫는 태그: </tag>
            if (content[0] == '/')
            {
                string closeName = content.Substring(1).TrimEnd();
                if (closeName.Length == 0 || !CloseableTags.Contains(closeName))
                {
                    return false;
                }

                endExclusive = closeIndex + 1;
                tagName = closeName;
                isClosing = true;
                innerBody = string.Empty;
                return true;
            }

            // 3. 여는 태그 이름 추출 (ASCII 영문자 및 하이픈)
            int nameEnd = 0;
            while (nameEnd < content.Length && (IsAsciiLetter(content[nameEnd]) || content[nameEnd] == '-'))
            {
                nameEnd++;
            }

            if (nameEnd == 0)
            {
                return false;
            }

            string candidateName = content.Substring(0, nameEnd);
            string remainder = content.Substring(nameEnd);

            // 자가 닫힘 접미사('/') 허용
            string trimmedRemainder = remainder.TrimEnd();
            if (trimmedRemainder.EndsWith("/", StringComparison.Ordinal))
            {
                trimmedRemainder = trimmedRemainder.Substring(0, trimmedRemainder.Length - 1).TrimEnd();
            }

            if (NoAttributeOpenTags.Contains(candidateName))
            {
                if (trimmedRemainder.Length != 0)
                {
                    return false;
                }

                endExclusive = closeIndex + 1;
                tagName = candidateName;
                isClosing = false;
                innerBody = string.Empty;
                return true;
            }

            if (OptionalAttributeOpenTags.Contains(candidateName))
            {
                if (trimmedRemainder.Length == 0 || IsValidTagArguments(candidateName, trimmedRemainder))
                {
                    endExclusive = closeIndex + 1;
                    tagName = candidateName;
                    isClosing = false;
                    innerBody = trimmedRemainder;
                    return true;
                }

                return false;
            }

            if (ValueOrAttributeOpenTags.Contains(candidateName))
            {
                if (trimmedRemainder.Length > 0 && IsValidTagArguments(candidateName, trimmedRemainder))
                {
                    endExclusive = closeIndex + 1;
                    tagName = candidateName;
                    isClosing = false;
                    innerBody = trimmedRemainder;
                    return true;
                }

                return false;
            }

            return false;
        }

        private static bool IsValidTagArguments(string tagName, string remainder)
        {
            if (string.IsNullOrEmpty(remainder))
            {
                return false;
            }

            // 형식 A: <tag=value ...>
            if (remainder[0] == '=')
            {
                return remainder.Length > 1 && !string.IsNullOrWhiteSpace(remainder.Substring(1));
            }

            // 형식 B: <tag attr=value ...> 또는 <sprite "AssetName" ...> / <sprite 0>
            if (!char.IsWhiteSpace(remainder[0]))
            {
                return false;
            }

            string trimmed = remainder.Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }

            if (HasAttributeAssignment(trimmed))
            {
                return true;
            }

            if (string.Equals(tagName, "sprite", StringComparison.OrdinalIgnoreCase))
            {
                // <sprite "AssetName" 0> 또는 <sprite 0>
                if (trimmed[0] == '"' || trimmed[0] == '\'' || char.IsDigit(trimmed[0]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasAttributeAssignment(string args)
        {
            // attr=value 패턴이 따옴표 바깥에 최소 1개 존재하는지 확인
            char quote = '\0';
            for (int i = 0; i < args.Length; i++)
            {
                char c = args[i];
                if (quote != '\0')
                {
                    if (c == quote) quote = '\0';
                    continue;
                }

                if (c == '"' || c == '\'')
                {
                    quote = c;
                    continue;
                }

                if (c == '=' && i > 0)
                {
                    // '=' 앞쪽의 속성 이름이 ASCII 식별자인지 확인
                    int p = i - 1;
                    while (p >= 0 && char.IsWhiteSpace(args[p])) p--;
                    if (p >= 0 && (IsAsciiLetter(args[p]) || args[p] == '-' || args[p] == '_'))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static SpriteTagReference ParseSpriteTagAttributes(string rawTag, string innerBody)
        {
            SpriteTagReference reference = new SpriteTagReference
            {
                RawTag = rawTag,
                AssetName = null,
                SpriteName = null,
                HasNameAttribute = false
            };

            if (string.IsNullOrEmpty(innerBody))
            {
                return reference;
            }

            int pos = 0;
            int len = innerBody.Length;

            SkipWhitespace(innerBody, ref pos);

            // Case 1: <sprite="AssetName" ...>
            if (pos < len && innerBody[pos] == '=')
            {
                pos++;
                SkipWhitespace(innerBody, ref pos);
                reference.AssetName = ReadAttributeValue(innerBody, ref pos);
            }
            // Case 2: <sprite "AssetName" ...>
            else if (pos < len && (innerBody[pos] == '"' || innerBody[pos] == '\''))
            {
                reference.AssetName = ReadAttributeValue(innerBody, ref pos);
            }

            // 나머지 key=value 속성 스캔
            while (pos < len)
            {
                SkipWhitespace(innerBody, ref pos);
                if (pos >= len)
                {
                    break;
                }

                int keyStart = pos;
                while (pos < len && !char.IsWhiteSpace(innerBody[pos]) && innerBody[pos] != '=')
                {
                    pos++;
                }

                string key = innerBody.Substring(keyStart, pos - keyStart);
                SkipWhitespace(innerBody, ref pos);

                if (pos < len && innerBody[pos] == '=')
                {
                    pos++;
                    SkipWhitespace(innerBody, ref pos);
                    string val = ReadAttributeValue(innerBody, ref pos);

                    if (string.Equals(key, "name", StringComparison.OrdinalIgnoreCase))
                    {
                        reference.HasNameAttribute = true;
                        reference.SpriteName = val;
                    }
                }
            }

            return reference;
        }

        private static string ReadAttributeValue(string text, ref int pos)
        {
            int len = text.Length;
            if (pos >= len)
            {
                return string.Empty;
            }

            if (text[pos] == '"' || text[pos] == '\'')
            {
                char quote = text[pos];
                pos++;
                int start = pos;
                while (pos < len && text[pos] != quote)
                {
                    pos++;
                }

                string val = text.Substring(start, pos - start);
                if (pos < len && text[pos] == quote)
                {
                    pos++;
                }
                return val;
            }
            else
            {
                int start = pos;
                while (pos < len && !char.IsWhiteSpace(text[pos]))
                {
                    pos++;
                }
                return text.Substring(start, pos - start);
            }
        }

        private static void SkipWhitespace(string text, ref int pos)
        {
            while (pos < text.Length && char.IsWhiteSpace(text[pos]))
            {
                pos++;
            }
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        private static bool IsAsciiHexDigit(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
        }
    }
}
#endif

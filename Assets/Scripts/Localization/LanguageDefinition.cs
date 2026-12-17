using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[System.Serializable]
public sealed class LanguageDefinition
{
    public const string ConfigResourcePath = "Localization/LanguageConfig";

    public int ID { get; }
    public string Code { get; }
    public string DisplayName { get; }
    public string FontKey { get; }
    public bool Enabled { get; }

    public LanguageDefinition(int id, string code, string displayName, string fontKey, bool enabled)
    {
        ID = id;
        Code = code ?? string.Empty;
        DisplayName = displayName ?? string.Empty;
        FontKey = fontKey ?? string.Empty;
        Enabled = enabled;
    }

    public static bool TryLoadFromResources(out List<LanguageDefinition> definitions, out string error)
    {
        TextAsset configAsset = Resources.Load<TextAsset>(ConfigResourcePath);
        if (configAsset == null)
        {
            definitions = new List<LanguageDefinition>();
            error = $"[LanguageDefinition] Resources/{ConfigResourcePath}.csv 파일을 찾을 수 없습니다.";
            return false;
        }

        return TryParseCsv(configAsset.text, out definitions, out error);
    }

    public static bool TryParseCsv(string csvText, out List<LanguageDefinition> definitions, out string error)
    {
        definitions = new List<LanguageDefinition>();
        error = null;

        if (!TrySplitPipeCsvLines(csvText, out List<string> lines, out error))
        {
            error = $"[LanguageDefinition] LanguageConfig.csv 파싱 실패: {error}";
            return false;
        }

        string[] headers = SplitHeaderLine(lines[0], out Dictionary<string, int> headerIndices, out string headerError);
        if (headers == null)
        {
            error = $"[LanguageDefinition] LanguageConfig.csv 헤더 오류: {headerError}";
            return false;
        }

        if (!TryGetRequiredColumn(headerIndices, "ID", out int idCol, out error) ||
            !TryGetRequiredColumn(headerIndices, "Code", out int codeCol, out error) ||
            !TryGetRequiredColumn(headerIndices, "DisplayName", out int displayNameCol, out error) ||
            !TryGetRequiredColumn(headerIndices, "Font", out int fontCol, out error) ||
            !TryGetRequiredColumn(headerIndices, "Enabled", out int enabledCol, out error))
        {
            error = $"[LanguageDefinition] LanguageConfig.csv {error}";
            return false;
        }

        HashSet<int> seenIds = new HashSet<int>();
        HashSet<string> seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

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
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: 열 개수 불일치 (기대: {headers.Length}, 실제: {cells.Length})";
                definitions.Clear();
                return false;
            }

            string idRaw = cells[idCol].Trim();
            string code = cells[codeCol].Trim();
            string displayName = cells[displayNameCol].Trim();
            string fontKey = cells[fontCol].Trim();
            string enabledRaw = cells[enabledCol].Trim();

            if (!int.TryParse(idRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) || id < 0)
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: 유효하지 않은 ID '{idRaw}'";
                definitions.Clear();
                return false;
            }

            if (!seenIds.Add(id))
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: 중복된 ID {id}";
                definitions.Clear();
                return false;
            }

            if (string.IsNullOrEmpty(code))
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: Code가 비어 있습니다.";
                definitions.Clear();
                return false;
            }

            if (!seenCodes.Add(code))
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: 중복된 Code '{code}'";
                definitions.Clear();
                return false;
            }

            if (string.IsNullOrEmpty(displayName))
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: DisplayName이 비어 있습니다 (Code={code}).";
                definitions.Clear();
                return false;
            }

            if (string.IsNullOrEmpty(fontKey))
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: Font가 비어 있습니다 (Code={code}).";
                definitions.Clear();
                return false;
            }

            if (!TryParseEnabledFlag(enabledRaw, out bool enabled))
            {
                error = $"[LanguageDefinition] LanguageConfig.csv L{lineNumber}: 유효하지 않은 Enabled 값 '{enabledRaw}' (Code={code}).";
                definitions.Clear();
                return false;
            }

            definitions.Add(new LanguageDefinition(id, code, displayName, fontKey, enabled));
        }

        if (definitions.Count == 0)
        {
            error = "[LanguageDefinition] LanguageConfig.csv에 유효한 언어 정의가 없습니다.";
            return false;
        }

        return true;
    }

    internal static bool TrySplitPipeCsvLines(string csvText, out List<string> lines, out string error)
    {
        lines = new List<string>();
        error = null;

        if (string.IsNullOrEmpty(csvText))
        {
            error = "CSV 내용이 비어 있습니다.";
            return false;
        }

        string text = csvText;
        if (text[0] == '\uFEFF')
        {
            text = text.Substring(1);
        }

        if (string.IsNullOrEmpty(text))
        {
            error = "CSV 내용이 비어 있습니다.";
            return false;
        }

        string[] rawLines = text.Split('\n');
        int lastNonEmptyIndex = rawLines.Length - 1;
        while (lastNonEmptyIndex >= 0 && StripCarriageReturns(rawLines[lastNonEmptyIndex]).Length == 0)
        {
            lastNonEmptyIndex--;
        }

        if (lastNonEmptyIndex < 0)
        {
            error = "헤더 행이 존재하지 않습니다.";
            return false;
        }

        for (int i = 0; i <= lastNonEmptyIndex; i++)
        {
            lines.Add(StripCarriageReturns(rawLines[i]));
        }

        return true;
    }

    internal static string[] SplitHeaderLine(
        string headerLine,
        out Dictionary<string, int> headerIndices,
        out string error)
    {
        headerIndices = new Dictionary<string, int>(StringComparer.Ordinal);
        error = null;

        if (string.IsNullOrEmpty(headerLine))
        {
            error = "헤더 행이 비어 있습니다.";
            return null;
        }

        string[] rawHeaders = headerLine.Split('|');
        string[] headers = new string[rawHeaders.Length];

        for (int i = 0; i < rawHeaders.Length; i++)
        {
            string h = rawHeaders[i].Trim();
            headers[i] = h;
            if (string.IsNullOrEmpty(h))
            {
                error = $"{i + 1}번째 헤더 이름이 비어 있습니다.";
                return null;
            }

            if (headerIndices.ContainsKey(h))
            {
                error = $"중복된 헤더 이름 '{h}'이(가) 존재합니다.";
                return null;
            }

            headerIndices.Add(h, i);
        }

        return headers;
    }

    internal static bool TryGetRequiredColumn(
        Dictionary<string, int> headerIndices,
        string columnName,
        out int columnIndex,
        out string error)
    {
        if (headerIndices != null && headerIndices.TryGetValue(columnName, out columnIndex))
        {
            error = null;
            return true;
        }

        columnIndex = -1;
        error = $"필수 헤더 '{columnName}'이(가) 누락되었습니다.";
        return false;
    }

    private static string StripCarriageReturns(string line)
    {
        if (string.IsNullOrEmpty(line) || line.IndexOf('\r') < 0)
        {
            return line ?? string.Empty;
        }

        return line.Replace("\r", string.Empty);
    }

    private static bool TryParseEnabledFlag(string raw, out bool enabled)
    {
        if (string.Equals(raw, "1", StringComparison.Ordinal) ||
            string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase))
        {
            enabled = true;
            return true;
        }

        if (string.Equals(raw, "0", StringComparison.Ordinal) ||
            string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase))
        {
            enabled = false;
            return true;
        }

        enabled = false;
        return false;
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

public static class MissingGlyphScanner
{
    // csvPath: UTF-8 CSV 경로, font: 검사할 TMP 폰트(메인 폰트 자산)
    public static void Scan(string csvPath, TMP_FontAsset font, char sep = '|')
    {
        var text = File.ReadAllText(csvPath, Encoding.UTF8);
        // 필요하면 정규화로 유사문자 바꿈 (아래 NFKC 예시 참고)
        // text = text.Normalize(NormalizationForm.FormKC);

        var counts = new Dictionary<int, int>();
        foreach (var ch in text)
        {
            if (ch == '\r' || ch == '\n' || ch == sep) continue;
            int code = ch;
            if (!counts.ContainsKey(code)) counts[code] = 0;
            counts[code]++;
        }

        var missing = new List<int>();
        foreach (var kv in counts.OrderBy(k => k.Key))
        {
            int code = kv.Key;
            if (!font.HasCharacter((int)code))
                missing.Add(code);
        }

        Debug.Log($"Total unique chars: {counts.Count}, Missing: {missing.Count}");
        foreach (var code in missing)
        {
            // 코드포인트와 보이는 문자 둘 다 출력
            string display = char.ConvertFromUtf32(code);
            Debug.Log($"MISSING: U+{code:X4} '{display}' count={counts[code]}");
        }
    }
}

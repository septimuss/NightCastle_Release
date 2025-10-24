using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

public class MissingGlyphRuntimeCheck : MonoBehaviour
{
    [SerializeField] private TextAsset csv;       // Resources 등에서 참조
    [SerializeField] private TMP_FontAsset font;  // 검사할 폰트

    [ContextMenu("Scan Now")]
    void Start()
    {
        if (csv == null || font == null)
        {
            Debug.LogWarning("csv 또는 font가 비어있습니다.");
            return;
        }

        var text = csv.text; // TextAsset은 UTF-8로 읽힘
        // text = text.Normalize(NormalizationForm.FormKC); // 옵션

        var unique = new SortedSet<int>();
        foreach (var ch in text)
        {
            if (ch == '\r' || ch == '\n' || ch == '|') continue;
            unique.Add(ch);
        }

        var missing = unique.Where(code => !font.HasCharacter((int)code)).ToList();

        Debug.Log($"[RuntimeScanner] Unique: {unique.Count}, Missing: {missing.Count}");
        foreach (int code in missing)
        {
            string display = char.ConvertFromUtf32(code);
            Debug.Log($"MISSING: U+{code:X4} '{display}'");
        }
    }
}

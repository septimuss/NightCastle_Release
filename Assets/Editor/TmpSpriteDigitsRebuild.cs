#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;

public static class TmpSpriteDigitsRebuild
{
    [MenuItem("Tools/TMP/Rebuild Digit Sprite Characters (0-9)")]
    public static void Rebuild()
    {
        var sa = Selection.activeObject as TMP_SpriteAsset;
        if (sa == null)
        {
            Debug.LogError("Select a TMP_SpriteAsset in Project view first.");
            return;
        }

        if (sa.spriteGlyphTable == null || sa.spriteGlyphTable.Count < 10)
        {
            Debug.LogError("Sprite Glyph Table is missing or has fewer than 10 entries.");
            return;
        }

        sa.spriteCharacterTable.Clear();

        // assume glyph index 0..9 are digits 0..9
        for (int i = 0; i < 10; i++)
        {
            var glyph = sa.spriteGlyphTable[i];
            if (glyph == null)
            {
                Debug.LogError($"Missing glyph at index {i}");
                return;
            }

            uint unicode = (uint)('0' + i);
            var ch = new TMP_SpriteCharacter(unicode, glyph);
            ch.name = ((char)unicode).ToString();
            sa.spriteCharacterTable.Add(ch);
        }

        sa.UpdateLookupTables();
        EditorUtility.SetDirty(sa);
        AssetDatabase.SaveAssets();
        Debug.Log("Rebuilt sprite characters for digits 0-9.");
    }
}
#endif

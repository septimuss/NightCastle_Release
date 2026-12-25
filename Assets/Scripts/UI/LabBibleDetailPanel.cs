using TMPro;
using UnityEngine;
using static LabBiblePreviewBuilder;

public sealed class LabBibleDetailPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text title, abilityTitle, level5Text, level10Text;
    [SerializeField] private TMP_Text nameText, levelText, costText, reasonText;
    [SerializeField] private TMP_Text[] statRows;
    [SerializeField] private TMP_Text confirmGuide, cancelGuide;

    private static string L(string key) => MenuDetailPanel.GetLocalized(key, "");

    public void Render(Item item, Preview p)
    {
        title.text = L("TXT_LAB_TOP");
        abilityTitle.text = L("LAB_ABILITIES");
        InputGlyphLabel.AttachOrGet(confirmGuide).SetEntries(new[] {
            InputGlyphLabel.GlyphEntry.ForAction("UI/Confirm", "KEY_CONFIRM", "Confirm", "  ") });
        InputGlyphLabel.AttachOrGet(cancelGuide).SetEntries(new[] {
            InputGlyphLabel.GlyphEntry.ForAction("UI/Cancle", "KEY_CANCEL", "Cancel", "  ") });
        foreach (var row in statRows) row.text = "";
        level5Text.text = level10Text.text = levelText.text = costText.text = reasonText.text = "";
        nameText.text = item == null ? L("LAB_NO_BIBLES") : L(item.itemName.ToString());
        if (item == null) return;

        if (p.Reason == "LAB_INVALID_DATA")
        {
            reasonText.text = L(p.Reason);
            return;
        }
        BibleAbilityTextFormatter.LabRows(p.Id, p.Level, out var five, out var ten);
        level5Text.text = five == "" && ten == "" ? L("LAB_NO_ABILITIES") : five;
        level10Text.text = ten;
        levelText.text = "Lv." + p.Level + (p.Max ? "" : " → " + (p.Level + 1));
        costText.text = p.Max ? "MAX" : L("BIBLE_UI_COST") + "  " + p.Cost.ToString("N0");
        reasonText.text = p.Max || p.Reason == null ? "" :
            L(p.Reason == "TXT_LAB_LEVEL_FAIL" ? "LAB_LEVEL_LIMIT" : p.Reason);

        var a = p.Current;
        var b = p.Next ?? a;
        int i = 0;
        void Row(string label, float x, float y, string unit, bool lower = false, bool signed = false)
        {
            if (i >= statRows.Length || (i != 0 && x == 0 && y == 0)) return;
            statRows[i++].text = label + "   " + Change(x, y, unit, lower, signed);
        }
        Row(L("LABEL_COST"), a.cost, b.cost, "", true);
        Row(L("LAB_MP_RATIO"), a.damageRatio * 100, b.damageRatio * 100, "%");
        Row(L("LABEL_HP_RECOVERY"), a.hpRecovery, b.hpRecovery, "%");
        Row(L("LABEL_SP_RECOVERY"), a.spRecovery, b.spRecovery, "%");
        Row(L("LABEL_DURATION"), a.duration, b.duration, "s", a.magicType == EMagicType.heal);
        Row(L("LABEL_TICK"), a.tick, b.tick, "s", true);
        Row("ATK", a.atkRatio * 100, b.atkRatio * 100, "%", false, true);
        float sign = a.magicType == EMagicType.enhance ? -100 : 100;
        Row("DEF", a.defRatio * sign, b.defRatio * sign, "%", false, true);
    }
}

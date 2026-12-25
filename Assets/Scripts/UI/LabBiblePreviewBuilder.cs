using System;
using System.Collections.Generic;
using System.Globalization;

public static class LabBiblePreviewBuilder
{
    public readonly struct Preview
    {
        public readonly int Id, Level, Cost, Souls;
        public readonly Magic Current, Next;
        public readonly string Reason;
        public bool Max => Level == 10;
        public bool CanUpgrade => Current != null && Next != null && Reason == null;

        public Preview(int id, int level, int cost, int souls, Magic current, Magic next, string reason)
        {
            Id = id;
            Level = level;
            Cost = cost;
            Souls = souls;
            Current = current;
            Next = next;
            Reason = reason;
        }
    }

    public static Preview Build(int id, int level, int playerLevel, int souls, int unitCost,
        IReadOnlyDictionary<(int, int), Magic> table)
    {
        Magic current = null, next = null;
        long price = (long)level * unitCost;
        bool valid = id > 0 && level >= 1 && level <= 10 && table != null &&
            table.TryGetValue((id, level), out current) && Matches(current, id, level) &&
            (level == 10 || (price >= 0 && price <= int.MaxValue &&
            table.TryGetValue((id, level + 1), out next) && Matches(next, id, level + 1) &&
            next.magicType == current.magicType));
        string reason = !valid ? "LAB_INVALID_DATA" : level == 10 ? "TXT_LAB_MAX_LEVEL" :
            level >= playerLevel ? "TXT_LAB_LEVEL_FAIL" : souls < price ? "TXT_LAB_RESULT_FAIL" : null;
        return new Preview(id, level, valid && level < 10 ? (int)price : 0, souls, current, next, reason);
    }

    private static bool Matches(Magic row, int id, int level) =>
        row != null && row.magicId == id && row.level == level && row.magicType != EMagicType.none;

    public static bool CanConfirm(Preview quoted, Preview live) =>
        quoted.CanUpgrade && live.CanUpgrade && quoted.Id == live.Id &&
        quoted.Level == live.Level && quoted.Cost == live.Cost;

    public static string Change(float from, float to, string unit, bool lowerBetter = false, bool signed = false)
    {
        string Value(float v) => v.ToString(signed ? "+0.##;-0.##;0" : "0.##", CultureInfo.InvariantCulture) + unit;
        if (Value(from) == Value(to)) return Value(from);
        string color = (to > from) != lowerBetter ? "#97ED9A" : "#FF8989";
        return Value(from) + " → <color=" + color + ">" + Value(to) + "</color>";
    }
}

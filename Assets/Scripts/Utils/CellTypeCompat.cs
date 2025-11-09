// CellTypeCompat.cs
using System;
using System.Collections.Generic;

public static class CellTypeCompat
{
#pragma warning disable 618 // 사용 중단(Obsolete) 멤버 참조 경고 억제
    private static readonly Dictionary<CellType, CellType> Map = new()
    {
        { CellType.DayTime,   CellType.None },
        { CellType.NightTime, CellType.None },
    };
#pragma warning restore 618

    public static CellType Sanitize(CellType input)
    {
        if (Map.TryGetValue(input, out var replaced))
            return replaced;

        // 방어 코드: 정의 밖 정수값이 들어오면 None으로 폴백
        if (!Enum.IsDefined(typeof(CellType), (int)input))
            return CellType.None;

        return input;
    }

    // 배열 인덱싱(아이콘/색상 등) 전에 안전 인덱스로 변환
    public static int ToSafeIndex(CellType input, int maxLength, int fallbackIndex = 0)
    {
        var v = (int)Sanitize(input);
        if (v < 0 || v >= maxLength) return fallbackIndex;
        return v;
    }
}

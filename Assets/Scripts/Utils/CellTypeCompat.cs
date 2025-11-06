// CellTypeCompat.cs
using System;
using System.Collections.Generic;

public static class CellTypeCompat
{
    // TODO: 여기에서 "폐기 대상 → 대체 타입"을 1곳에서만 정의
    // 예: Hospital(기존 값) → None 로 치환한다고 가정
    private static readonly Dictionary<CellType, CellType> Map = new()
    {
        // { CellType.Hospital, CellType.None },   // ← 실제 폐기 대상/대체값으로 수정
        // { CellType.SomeDeprecated, CellType.Normal },
    };

    public static CellType Sanitize(CellType input)
    {
        if (Map.TryGetValue(input, out var replaced))
            return replaced;

        // 혹시 모를 범위 밖 정수(손상/구버전) 방어:
        if (!Enum.IsDefined(typeof(CellType), (int)input))
            return CellType.None;

        return input;
    }

    // 인덱스 접근 전에 안전 범위 보정용 (아이콘/색상 배열 등)
    public static int ToSafeIndex(CellType input, int maxLength, int fallbackIndex = 0)
    {
        var v = (int)Sanitize(input);
        if (v < 0 || v >= maxLength) return fallbackIndex;
        return v;
    }
}

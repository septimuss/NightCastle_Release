using UnityEngine;

public class ResolutionData
{
    public readonly int Width;
    public readonly int Height;
    public RefreshRate RefreshRateRatio;

    public ResolutionData(int width, int height, RefreshRate refreshRateRatio)
    {
        Width = width;
        Height = height;
        RefreshRateRatio = refreshRateRatio;
    }

    public override string ToString()
    {
        // RefreshRateRatio을 반올림
        float refreshRate = Mathf.Round((float)RefreshRateRatio.value);
        return $"{Width} x {Height} ({refreshRate}){GetRecommendedSymbol()}";
    }

    // 16대 9비율이면 *을 출력하는 함수
    private string GetRecommendedSymbol()
    {
        return ResolutionUtility.Check16To9Ratio(Width, Height) ? "*" : string.Empty;
    }
}
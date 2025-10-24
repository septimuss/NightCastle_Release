using UnityEngine;

public static class ResolutionUtility
{
    /// <summary>
    /// Width가 1024 이상이면 True를 반환합니다.
    /// </summary>
    /// <param name="width">검사할 값</param>
    /// <returns>1024이상이면 True, 아닐시 False</returns>
    public static bool CheckMinimumResolution(int width)
    {
        if (width >= 1024)
            return true;

        return false;
    }

    /// <summary>
    /// 16대 9비율이면 True를 반환합니다.
    /// </summary>
    /// <param name="width">검사할 Width 값</param>
    /// <param name="height">검사할 Height 값</param>
    /// <returns>16대 9비율이라면 True를 반환합니다.</returns>
    public static bool Check16To9Ratio(int width, int height)
    {
        float aspectRatio = (float)width / height;
        return Mathf.Approximately(aspectRatio, 16.0f / 9.0f);
    }
}
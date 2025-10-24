using UnityEngine;

public static class VectorUtils
{
    /// <summary>
    /// Vector3에서 X, Y만 가져와 Vector2로 변환
    /// </summary>
    public static Vector2 ToV2(this Vector3 v3)
    {
        return new Vector2(v3.x, v3.y);
    }

    /// <summary>
    /// Vector2를 Z=0인 Vector3로 변환
    /// </summary>
    public static Vector3 ToV3(this Vector2 v2)
    {
        return new Vector3(v2.x, v2.y, 0f);
    }

    /// <summary>
    /// Vector2를 원하는 Z 값으로 Vector3 변환
    /// </summary>
    public static Vector3 ToV3(this Vector2 v2, float z)
    {
        return new Vector3(v2.x, v2.y, z);
    }
    /// <summary>
    /// 기준점(origin)으로부터 가장 먼 위치를 반환합니다.
    /// </summary>
    /// <param name="origin">기준 위치</param>
    /// <param name="a">첫 번째 후보</param>
    /// <param name="b">두 번째 후보</param>
    /// <param name="c">세 번째 후보</param>
    /// <returns>가장 먼 Vector2</returns>
    public static Vector2 GetFurthest(Vector2 origin, Vector2 a, Vector2 b, Vector2 c)
    {
        float distA = Vector2.SqrMagnitude(a - origin);
        float distB = Vector2.SqrMagnitude(b - origin);
        float distC = Vector2.SqrMagnitude(c - origin);

        if (distA >= distB && distA >= distC)
            return a;
        else if (distB >= distA && distB >= distC)
            return b;
        else
            return c;
    }
    /// <summary>
    /// 기준점(origin)으로부터 가장 가까운 위치를 반환합니다.
    /// </summary>
    /// <param name="origin">기준 위치</param>
    /// <param name="a">첫 번째 후보</param>
    /// <param name="b">두 번째 후보</param>
    /// <param name="c">세 번째 후보</param>
    /// <returns>가장 가까운 Vector2</returns>
    public static Vector2 GetClosest(Vector2 origin, Vector2 a, Vector2 b, Vector2 c)
    {
        float distA = Vector2.SqrMagnitude(a - origin);
        float distB = Vector2.SqrMagnitude(b - origin);
        float distC = Vector2.SqrMagnitude(c - origin);

        if (distA <= distB && distA <= distC)
            return a;
        else if (distB <= distA && distB <= distC)
            return b;
        else
            return c;
    }
}

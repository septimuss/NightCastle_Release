using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

public static class DataUtils
{
    public static Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(
    List<TValue> list,
    Func<TValue, TKey> keySelector)
    {
        var dict = new Dictionary<TKey, TValue>();

        foreach (var item in list)
        {
            TKey key = keySelector(item);
            if (!dict.ContainsKey(key))
            {
                dict.Add(key, item);
            }
            else
            {
                Debug.LogWarning($"중복된 키: {key}");
            }
        }

        return dict;
    }
    public static Dictionary<TKey, List<TValue>> ToMultiDictionary<TKey, TValue>(
        List<TValue> list,
        Func<TValue, TKey> keySelector)
    {
        var dict = new Dictionary<TKey, List<TValue>>();

        foreach (var item in list)
        {
            TKey key = keySelector(item);
            if (!dict.ContainsKey(key))
                dict[key] = new List<TValue>();

            dict[key].Add(item);
        }

        return dict;
    }
    public static List<TValue> ToList<TKey, TValue>(
    Dictionary<TKey, TValue> dict)
    {
        return new List<TValue>(dict.Values);
    }
    public static class NativeLeakTraceBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void EnableLeakTrace()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            NativeLeakDetection.Mode = NativeLeakDetectionMode.EnabledWithStackTrace;
#endif
            Debug.Log("Native leak stack traces enabled.");
        }
    }
}

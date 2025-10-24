using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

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

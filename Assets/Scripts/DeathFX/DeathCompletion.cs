using UnityEngine;

public sealed class DeathCompletion
{
    static long serial;
    readonly long id = ++serial;
    public bool Done { get; private set; }
    public bool Cancelled { get; private set; }
    public static bool Trace;

    [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    public void Log(string message)
    {
        if (Trace) Debug.Log($"Death#{id} {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} f={Time.frameCount} t={Time.realtimeSinceStartup:F3} scale={Time.timeScale} {message}");
    }

    public void Finish(string reason, bool cancel = false)
    {
        if (Done) return;
        Done = true;
        Cancelled = cancel;
        Log(reason);
    }
}

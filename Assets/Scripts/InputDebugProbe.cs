using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10000)]
public class InputDebugProbe : MonoBehaviour
{
    public PlayerInput playerInput;

    string lastMap;
    string lastScheme;

    void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        // null-conditional + null-coalescing
        lastMap = playerInput.currentActionMap?.name ?? "";
        lastScheme = playerInput.currentControlScheme ?? "";

        playerInput.onControlsChanged += OnControlsChanged;
        Debug.Log($"[Probe] init map={lastMap}, scheme={lastScheme}");
    }

    void OnDestroy()
    {
        if (playerInput != null) playerInput.onControlsChanged -= OnControlsChanged;
    }

    void OnControlsChanged(PlayerInput pi)
    {
        var map = pi.currentActionMap?.name ?? "";
        var scheme = pi.currentControlScheme ?? "";

        if (map != lastMap)
        {
            Debug.Log($"[Probe] ActionMap changed: {lastMap} -> {map}");
            lastMap = map;
        }
        if (scheme != lastScheme)
        {
            Debug.Log($"[Probe] Scheme changed: {lastScheme} -> {scheme}");
            lastScheme = scheme;
        }
    }
}

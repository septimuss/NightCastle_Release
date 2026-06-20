using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class ClearedWaveSceneObjectActivator : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("활성/비활성 상태를 변경할 대상입니다. 비워두면 자기 자신을 대상으로 사용합니다.")]
    [SerializeField] private GameObject targetObject;

    [Header("Cleared Wave Condition")]
    [Tooltip("비워두면 현재 씬 이름을 사용합니다. 특정 clearedWaves 키를 직접 지정하고 싶을 때만 입력하세요.")]
    [SerializeField] private string overrideSceneName;

    [Header("Result")]
    [Tooltip("현재 씬 이름이 DataBase.clearedWaves에 true로 저장되어 있을 때 적용할 active 상태입니다.")]
    [SerializeField] private bool activeWhenCleared = true;

    [Tooltip("클리어되지 않은 경우에도 active 상태를 강제로 적용할지 여부입니다.")]
    [SerializeField] private bool applyWhenNotCleared = false;

    [Tooltip("클리어되지 않은 경우 적용할 active 상태입니다. applyWhenNotCleared가 true일 때만 사용됩니다.")]
    [SerializeField] private bool activeWhenNotCleared = false;

    [Header("Timing")]
    [Tooltip("씬 로드 직후 다른 매니저들의 초기화가 끝나도록 몇 프레임 늦게 검사할지 설정합니다.")]
    [SerializeField] private int delayFrames = 1;

    [Header("Debug")]
    [SerializeField] private bool logResult = false;

    private bool hasApplied;

    private void Start()
    {
        StartCoroutine(ApplyOnceRoutine());
    }

    private IEnumerator ApplyOnceRoutine()
    {
        if (hasApplied)
        {
            yield break;
        }

        hasApplied = true;

        int frameCount = Mathf.Max(0, delayFrames);
        for (int i = 0; i < frameCount; i++)
        {
            yield return null;
        }

        Apply();
    }

    private void Apply()
    {
        GameObject target = targetObject != null ? targetObject : gameObject;

        if (target == null)
        {
            return;
        }

        DataBase db = DataBase.Instance;
        if (db == null)
        {
            if (logResult)
            {
                Debug.LogWarning($"{nameof(ClearedWaveSceneObjectActivator)}: DataBase.Instance가 없어 active 상태를 변경하지 않았습니다.", this);
            }

            return;
        }

        string sceneName = string.IsNullOrEmpty(overrideSceneName)
            ? SceneManager.GetActiveScene().name
            : overrideSceneName;

        bool isCleared =
            db.clearedWaves != null &&
            db.clearedWaves.TryGetValue(sceneName, out bool clearedValue) &&
            clearedValue;

        if (isCleared)
        {
            target.SetActive(activeWhenCleared);

            if (logResult)
            {
                Debug.Log($"{nameof(ClearedWaveSceneObjectActivator)}: clearedWaves[{sceneName}] == true. {target.name}.SetActive({activeWhenCleared})", this);
            }

            return;
        }

        if (applyWhenNotCleared)
        {
            target.SetActive(activeWhenNotCleared);

            if (logResult)
            {
                Debug.Log($"{nameof(ClearedWaveSceneObjectActivator)}: clearedWaves[{sceneName}] != true. {target.name}.SetActive({activeWhenNotCleared})", this);
            }
        }
        else if (logResult)
        {
            Debug.Log($"{nameof(ClearedWaveSceneObjectActivator)}: clearedWaves[{sceneName}] != true. active 상태를 변경하지 않았습니다.", this);
        }
    }
}
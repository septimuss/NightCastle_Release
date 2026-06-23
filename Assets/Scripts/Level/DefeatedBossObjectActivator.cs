using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class DefeatedBossObjectActivator : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("활성/비활성 상태를 변경할 대상입니다. 비워두면 자기 자신을 대상으로 사용합니다.")]
    [SerializeField] private GameObject targetObject;

    [Header("Defeated Boss Condition")]
    [Tooltip("DataBase.defeatedBosses에서 검사할 bossId입니다.")]
    [SerializeField] private string bossId;

    [Header("Result")]
    [Tooltip("bossId에 해당하는 defeatedBosses 값이 true일 때 적용할 active 상태입니다.")]
    [SerializeField] private bool activeWhenDefeated = true;

    [Tooltip("보스가 처치되지 않은 경우에도 active 상태를 강제로 적용할지 여부입니다.")]
    [SerializeField] private bool applyWhenNotDefeated = false;

    [Tooltip("보스가 처치되지 않은 경우 적용할 active 상태입니다. applyWhenNotDefeated가 true일 때만 사용됩니다.")]
    [SerializeField] private bool activeWhenNotDefeated = false;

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

        if (string.IsNullOrEmpty(bossId))
        {
            if (logResult)
            {
                Debug.LogWarning($"{nameof(DefeatedBossObjectActivator)}: bossId가 비어 있어 active 상태를 변경하지 않았습니다.", this);
            }

            return;
        }

        DataBase db = DataBase.Instance;
        if (db == null)
        {
            if (logResult)
            {
                Debug.LogWarning($"{nameof(DefeatedBossObjectActivator)}: DataBase.Instance가 없어 active 상태를 변경하지 않았습니다.", this);
            }

            return;
        }

        bool isDefeated =
            db.defeatedBosses != null &&
            db.defeatedBosses.TryGetValue(bossId, out bool defeatedValue) &&
            defeatedValue;

        if (isDefeated)
        {
            target.SetActive(activeWhenDefeated);

            if (logResult)
            {
                Debug.Log($"{nameof(DefeatedBossObjectActivator)}: defeatedBosses[{bossId}] == true. {target.name}.SetActive({activeWhenDefeated})", this);
            }

            return;
        }

        if (applyWhenNotDefeated)
        {
            target.SetActive(activeWhenNotDefeated);

            if (logResult)
            {
                Debug.Log($"{nameof(DefeatedBossObjectActivator)}: defeatedBosses[{bossId}] != true. {target.name}.SetActive({activeWhenNotDefeated})", this);
            }
        }
        else if (logResult)
        {
            Debug.Log($"{nameof(DefeatedBossObjectActivator)}: defeatedBosses[{bossId}] != true. active 상태를 변경하지 않았습니다.", this);
        }
    }
}
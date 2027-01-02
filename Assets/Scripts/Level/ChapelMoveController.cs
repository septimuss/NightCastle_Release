using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChapelMoveController : MonoBehaviour
{
    [Header("Chapel Move Settings")]
    [SerializeField] public string targetEmptyChapelName; // 이동할 EmptyChapel 씬 이름 (인스펙터에서 입력)

    /// <summary>
    /// 지정된 EmptyChapel로 이동하는 메서드
    /// </summary>
    public void MoveToEmptyChapel()
    {
        if (LoadingSceneController.IsTransitioning) return;
        if (string.IsNullOrEmpty(targetEmptyChapelName))
        {
            Debug.LogError("targetEmptyChapelName이 설정되지 않았습니다.");
            return;
        }

        StartCoroutine(ChapelMoveSequence());
    }

    private IEnumerator ChapelMoveSequence()
    {
        // 현재 게임 데이터 저장
        DataBase.Instance.SaveToDataBase();

        // chapelSceneName 변경 (chapel로 대체되는 구조)
        DataBase.Instance.chapelSceneName = targetEmptyChapelName;

        // 씬 로딩 시작
        LoadingSceneController.Instance.LoadGameplayScene("Chapel", OnSceneLoadComplete);

        yield return null;
    }

    /// <summary>
    /// 씬 로드 완료 후 호출되는 콜백 메서드
    /// MoveToStartPoint와 동일한 로직 적용
    /// </summary>
    private void OnSceneLoadComplete()
    {
        DataBase.Instance.CreatePlayerCharacter(Parser.Instance.loadPos);
        DataBase.Instance.LoadFromDataBase();

        // 별도 상점 씬(Rebecca) 진입 시 정지됐던 시간·UI·스태미나·입력·일시정지 복원
        WorldTime.WorldTime.Instance.StartWorldTime();
        InGameUIManager.Instance.UISetActive(true);
        DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
        DataBase.Instance.PauseGame(false);
        InputManager.Instance.SwitchActionMap("Player");

        if (MapManager.Instance != null)
        {
            MapManager.Instance.UpdateCurrentChapelInMap();
        }
    }

    /// <summary>
    /// 외부에서 targetEmptyChapelName을 설정하는 메서드
    /// </summary>
    public void SetTargetChapelName(string chapelName)
    {
        targetEmptyChapelName = chapelName;
    }
}

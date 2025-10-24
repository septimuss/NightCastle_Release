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
        LoadingSceneController.Instance.LoadScene("Chapel", OnSceneLoadComplete);

        yield return null;
    }

    /// <summary>
    /// 씬 로드 완료 후 호출되는 콜백 메서드
    /// MoveToStartPoint와 동일한 로직 적용
    /// </summary>
    private void OnSceneLoadComplete()
    {
        // 저장된 데이터 로드
        DataBase.Instance.LoadFromDataBase();

        // 플레이어 캐릭터를 loadPos 위치에 생성
        DataBase.Instance.CreatePlayerCharacter(Parser.Instance.loadPos);
    }

    /// <summary>
    /// 외부에서 targetEmptyChapelName을 설정하는 메서드
    /// </summary>
    public void SetTargetChapelName(string chapelName)
    {
        targetEmptyChapelName = chapelName;
    }
}
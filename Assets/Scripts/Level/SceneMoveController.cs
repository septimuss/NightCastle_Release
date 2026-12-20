using System.Collections;
using System.Collections.Generic;
using Asset.Scripts.Manager;
using TMPro;
using UnityEngine;

enum SceneMoveType
{
    ToEmptyChapel,
    FromChapel,
    Normal,
    Intro,
    Inn,
    Laboratory,
    Smith,
    Rebecca,
}

public class SceneMoveController : MonoBehaviour
{
    [Header("인터렉션")]
    [SerializeField] private InteractionManager interactionManager;
    [Header("SceneMove Data")]
    [SerializeField] SceneMoveType direction;
    [SerializeField] private string sceneName; // 이동할 씬 Name 인스펙터에서 입력
    [SerializeField] private int sceneMoveId;
    [SerializeField] private int startPosid;

    private List<ChapelInfo> emptyChapels;
    private ChapelInfo chapelInfo;
    private bool notGameSceneMove;
    private RebeccaChapelVisual rebeccaChapelVisual;

    private void Awake()
    {
        if(TryGetComponent(out InteractionManager _manager))
        {
            interactionManager = _manager;
        }
        TryGetComponent(out rebeccaChapelVisual);

    }

    private void OnEnable()
    {
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered += HandleInteraction;
        }
    }

    private void OnDisable()
    {
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered -= HandleInteraction;
        }
    }

    private void HandleInteraction()
    {
        // Chapel 레베카: 미출력 1회성 대사가 있으면 씬 이동 대신 인게임에서 대사를 재생한다.
        if (rebeccaChapelVisual != null && rebeccaChapelVisual.TryStartPendingDialog())
        {
            return;
        }

        InputManager.Instance.SaveCurrentActionMap();
        SceneMoveDataGenerate();
    }

    private void SceneMoveDataGenerate()
    {
        InGameUIManager.Instance.bossUI.ToggleHpBar(false);
        InGameUIManager.Instance.ToggleTutorialText(false);
        InputManager.Instance.SaveCurrentActionMap();
        switch (direction)
        {
            case SceneMoveType.ToEmptyChapel:
                // EmptyChapel로 들어갈때 현재 샤펠로 지정된 곳인지 체크한다.
                if (DataBase.Instance.chapelSceneName == sceneName)
                {
                    // sceneName을 샤펠로 바꾸고, chapelInfo.csv에서 sceneMoveId를 newMoveId 컬럼값으로 대체한다.
                    sceneName = "Chapel";
                    chapelInfo = Parser.Instance.chapelInfos.Find(x => x.sceneMoveId == sceneMoveId);
                    sceneMoveId = chapelInfo.newMoveId;
                    Debug.Log(sceneMoveId);
                }
                break;
            case SceneMoveType.FromChapel:
                // 샤펠에서 나갈때 원래 EmptyChapel의 씬네임과 sceneMoveId를 찾아서 해당값으로 교체한다.
                emptyChapels = Parser.Instance.chapelInfos.FindAll(x => x.emptyChapelName == DataBase.Instance.chapelSceneName);
                chapelInfo = emptyChapels.Find(x => x.newMoveId == sceneMoveId);
                sceneMoveId = chapelInfo.sceneMoveId;
                sceneName = chapelInfo.moveToSceneName;
                break;
            case SceneMoveType.Normal:
                break;
            default:
                notGameSceneMove = true;
                break;
        }
        if (notGameSceneMove)
        {
            NotGameSceneMove();
        }
        else
        {
            GameSceneMove();
        }
    }

    private void NotGameSceneMove()
    {
        DataBase.Instance.SaveToDataBase();
        string scene = direction.ToString();
        WorldTime.WorldTime.Instance.TimeStop();
        InGameUIManager.Instance.UISetActive(false);
        InputManager.Instance.SaveCurrentActionMap();
        InputManager.Instance.SwitchActionMap("UI");
        LoadingSceneController.Instance.LoadScene(scene);
    }
    private void GameSceneMove()
    {
        DataBase.Instance.SaveToDataBase();
        LoadingSceneController.Instance.LoadScene(sceneName, MoveToStartPoint);
    }
    private void MoveToStartPoint()
    {
        if (sceneName != "BossRoomLilith" || sceneName != "Stage5_1")
        {
            DaynightManager.Instance.DaynightSetting();
        }
        Vector2 startPos = new Vector2(0f, 0f);
        int i;
        if(startPosid == 1)
        {
            i = 2;
        }
        else
        {
            i = 1;
        }
        if (Parser.Instance.sceneMovesDict.TryGetValue((sceneMoveId, i), out SceneMoveInfo data))
        {
            startPos = new Vector2(data.positionX, data.positionY);
        }
        DataBase.Instance.CreatePlayerCharacter(startPos);
        DataBase.Instance.LoadFromDataBase();
        InputManager.Instance.LoadCurrentActionMap();
    }

}

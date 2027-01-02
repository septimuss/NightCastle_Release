using NightCastle.Transitions;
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

    [SerializeField] private FieldWipeDirection wipeDirection = FieldWipeDirection.Auto;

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
        if (LoadingSceneController.IsTransitioning) return;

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
        string source = gameObject.scene.name;
        string destination = sceneName;
        int id = sceneMoveId;
        int side = startPosid;
        var loader = LoadingSceneController.Instance;
        if (direction == SceneMoveType.Normal && IsField(source) && IsField(destination))
        {
            var travel = ResolveDirection(id, side, wipeDirection);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string reason = wipeDirection != FieldWipeDirection.Auto ? "manual" :
                travel == FieldWipeDirection.Auto ? "missing or ambiguous pair" : "coordinate pair";
            Debug.Log($"Field {source} -> {destination}, id={id}, startPosid={side}: {travel} ({reason})");
#endif
            loader.LoadFieldScene(destination, travel, () => MoveToStartPoint(destination, id, side));
            return;
        }

        loader.LoadScene(destination, () =>
        {
            MoveToStartPoint(destination, id, side);
            InputManager.Instance.LoadCurrentActionMap();
        });
    }

    // Normal is also serialized on chapel returns, boss doors and test exits.
    private static bool IsField(string scene) => scene is
        "Start" or "Stage1_1" or "Stage1_2" or "Stage2_1" or "Stage2_2" or
        "Stage3_1" or "Stage3_2" or "Stage3_3" or "Stage4_1" or "Stage4_2" or "Stage5_1";

    private static FieldWipeDirection ResolveDirection(int id, int side, FieldWipeDirection manual)
    {
        if (manual != FieldWipeDirection.Auto) return manual;
        var pairs = Parser.Instance.sceneMovesDict;
        if ((side != 1 && side != 2) || pairs == null ||
            !pairs.TryGetValue((id, side), out var from) ||
            !pairs.TryGetValue((id, 3 - side), out var to))
            return FieldWipeDirection.Auto;

        return PixelTransition.FromPair(new Vector2(from.positionX, from.positionY),
                                        new Vector2(to.positionX, to.positionY));
    }

    private static void MoveToStartPoint(string sceneName, int sceneMoveId, int startPosid)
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
        if (Parser.Instance.sceneMovesDict != null &&
            Parser.Instance.sceneMovesDict.TryGetValue((sceneMoveId, i), out SceneMoveInfo data))
        {
            startPos = new Vector2(data.positionX, data.positionY);
        }
        DataBase.Instance.CreatePlayerCharacter(startPos);
        DataBase.Instance.LoadFromDataBase();
    }

}

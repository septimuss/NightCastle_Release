using NightCastle.Transitions;
using Asset.Scripts.Manager;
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

        SceneMoveDataGenerate();
    }

    private void SceneMoveDataGenerate()
    {
        InGameUIManager.Instance.bossUI.ToggleHpBar(false);
        InGameUIManager.Instance.ToggleTutorialText(false);
        string source = gameObject.scene.name;
        string destination = sceneName;
        int spawnId = sceneMoveId;
        int chapelDoor = 0;
        switch (direction)
        {
            case SceneMoveType.ToEmptyChapel:
                var entry = Parser.Instance.chapelInfos.Find(x =>
                    x.emptyChapelName == sceneName && x.sceneMoveId == sceneMoveId);
                chapelDoor = entry.newMoveId;
                if (DataBase.Instance.chapelSceneName == sceneName)
                {
                    destination = "Chapel";
                    spawnId = chapelDoor;
                }
                break;
            case SceneMoveType.FromChapel:
                var exit = Parser.Instance.chapelInfos.Find(x =>
                    x.emptyChapelName == DataBase.Instance.chapelSceneName && x.newMoveId == sceneMoveId);
                destination = exit.moveToSceneName;
                spawnId = exit.sceneMoveId;
                chapelDoor = exit.newMoveId;
                break;
            case SceneMoveType.Normal:
                // Empty chapels use Normal for their walking exits.
                if (source.StartsWith("EmptyChapel", System.StringComparison.Ordinal))
                    chapelDoor = Parser.Instance.chapelInfos.Find(x =>
                        x.emptyChapelName == source && x.sceneMoveId == sceneMoveId).newMoveId;
                break;
            default:
                NotGameSceneMove();
                return;
        }
        GameSceneMove(source, destination, spawnId, chapelDoor);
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
    private void GameSceneMove(string source, string destination, int id, int chapelDoor)
    {
        DataBase.Instance.SaveToDataBase();
        int side = startPosid;
        var loader = LoadingSceneController.Instance;
        bool fieldMove = direction == SceneMoveType.Normal && IsField(source) && IsField(destination);
        bool entering = direction == SceneMoveType.ToEmptyChapel;
        string stage = entering ? source : destination;
        bool chapelWalk = chapelDoor is 1 or 2 && stage != "Start" && IsField(stage);
        if (fieldMove || chapelWalk)
        {
            var travel = wipeDirection;
            if (travel == FieldWipeDirection.Auto)
                travel = chapelWalk ? ChapelDirection(chapelDoor, entering) : ResolveDirection(id, side);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string reason = wipeDirection != FieldWipeDirection.Auto ? "manual" :
                chapelWalk ? $"chapel door {chapelDoor}" :
                travel == FieldWipeDirection.Auto ? "missing or ambiguous pair" : "coordinate pair";
            Debug.Log($"Field {source} -> {destination}, id={id}, startPosid={side}: {travel} ({reason})");
#endif
            loader.LoadFieldScene(destination, travel, () => MoveToStartPoint(destination, id, side));
            return;
        }

        loader.LoadFieldScene(destination, FieldWipeDirection.Auto, () => MoveToStartPoint(destination, id, side));
    }

    // Chapel and stage coordinates differ. Door 1 is on the left, door 2 on the right.
    // Walking into the chapel reverses the direction of walking out through that door.
    private static FieldWipeDirection ChapelDirection(int door, bool entering)
    {
        bool right = door == 1 ? entering : !entering;
        return right ? FieldWipeDirection.Right : FieldWipeDirection.Left;
    }

    private static bool IsField(string scene) => scene is
        "Start" or "Stage1_1" or "Stage1_2" or "Stage2_1" or "Stage2_2" or
        "Stage3_1" or "Stage3_2" or "Stage3_3" or "Stage4_1" or "Stage4_2" or "Stage5_1";

    private static FieldWipeDirection ResolveDirection(int id, int side)
    {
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
        var db = DataBase.Instance;
        if (sceneName == "EmptyChapel1001" && !db.introClear && db.playerController &&
            db.playerController.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
            return;
        DataBase.Instance.CreatePlayerCharacter(startPos);
        DataBase.Instance.LoadFromDataBase();
    }

}

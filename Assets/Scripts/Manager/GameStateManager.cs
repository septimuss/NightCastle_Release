using Asset.Scripts.Interface;
using Asset.Scripts.Scene;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Asset.Scripts.Manager
{
    public class GameStateManager : Singleton<GameStateManager>
    {

        [HideInInspector] public Inventory inventory;
        [HideInInspector] public InGameUIManager ingameUI;
        [HideInInspector] public DaynightManager daynightManager;
        [HideInInspector] public RoomManager roomManager;
        [HideInInspector] public MapUI mapUI;

        public IGameState activeState;
        [HideInInspector] public bool titleLoaded;
        [HideInInspector] public bool stageLoaded;
        [HideInInspector] public bool gameoverLoaded;
        [HideInInspector] public bool endingLoaded;
        [HideInInspector] public bool activeGameover;
        [HideInInspector] public bool activeLastDay;
        [HideInInspector] public bool activeEnding;
        [HideInInspector] public bool activeDemoEnd;

        [SerializeField] public float deathSquenceTime;
        [SerializeField] private float enochRunDuration;


        // 타이틀 화면에서 신규 게임을 선택했는지 체크한다.
        private bool newGame;
        private GameDifficulty pendingNewGameDifficulty = GameDifficulty.Normal;

        public void SetNewGameDifficulty(GameDifficulty difficulty)
        {
            pendingNewGameDifficulty = DifficultySettings.Normalize(difficulty);
        }

        public void ClearNewGameDifficulty()
        {
            pendingNewGameDifficulty = GameDifficulty.Normal;
        }

        public void ApplyNewGameDifficulty()
        {
            DataBase.Instance.SetDifficulty(pendingNewGameDifficulty);
            ClearNewGameDifficulty();
        }
        // 테스트 맵으로 진입할때 true로 변경
        public bool testmap;

        public bool NewGame
        {
            get { return newGame; }
            set { newGame = value; }
        }

        private void Awake()
        {
            //
            //PlayerPrefs.DeleteAll();
            inventory = Inventory.Instance;
            InputManager.Instance.gameObject.SetActive(true);
        }

        void Start()
        {
            activeState = new Title(this);
        }
        void Update()
        {
            if(activeState != null)
            {
                activeState.StateUpdate();
            }
        }

        public void NewGameStart(bool _value)
        {
            // 신규 게임을 선택했으면 단순 scenemove가 아니므로 false
            newGame = _value;
        }

        public void ResetGame()
        {
            titleLoaded = false;
            stageLoaded = false;
            gameoverLoaded = false;
            endingLoaded = false;
            activeLastDay = false;
            activeEnding = false;
            activeDemoEnd = false;
            activeGameover = false;
            WorldTime.WorldTime.Instance.initWorldTIme();
            WorldTime.WorldTime.Instance.TimeStop();
            DataBase.Instance.chapelSceneName = null;
            DataBase.Instance.ResetGameData();
            // 맵 데이터 초기화
            MapManager.Instance.ClearMapData();
        }

        public void TitleLoaded()
        {
            ClearNewGameDifficulty();
            ResetGame();
        }
        public void GameoverLoaded()
        {
            InputManager.Instance.SwitchActionMap("UI");
        }

        public void NewGameSetting()
        {
            InGameUIManager.Instance.UISetActive(false);
            InGameUIManager.Instance.dayDisplay.DisplayClear();

            var boot = FindFirstObjectByType<StartSceneBootstrapper>();
            if (boot != null)
            {
                boot.BeginNewGameIntro();
            }
            else
            {
                // 부트스트랩이 씬에 없을 때의 최소 fallback
                DataBase.Instance.CreatePlayerCharacter(Parser.Instance.introPos);
            }
        }


        public void LoadStageSetting()
        {
            DataBase.Instance.CreatePlayerCharacter(Parser.Instance.innPos);
            WorldTime.WorldTime.Instance.StartWorldTime();
            if (daynightManager == null)
            {
                daynightManager = DaynightManager.Instance;
            }
            if (ingameUI == null)
            {
                ingameUI = InGameUIManager.Instance;
            }
            if(mapUI == null)
            {
                mapUI = MapUI.Instance;
            }
            InGameUIManager.Instance.UISetActive(true);
            if (SceneManager.GetActiveScene().name != "BossRoomLilith" || SceneManager.GetActiveScene().name != "Stage5_1")
            {
                DaynightManager.Instance.DaynightSetting();
            }
            InGameUIManager.Instance.dayDisplay.CheckDayChange();
            InGameUIManager.Instance.dayDisplay.DayDisplay();
            InputManager.Instance.SwitchActionMap("Player");
            if (SteamAchievementManager.I != null)
            {
                // 메서드 이름을 위에서 변경한 이름(CheckDoomsdayAchievement)으로 호출
                SteamAchievementManager.I.CheckDoomsdayAchievement(WorldTime.WorldTime.Instance.currentTime.days);
            }
        }
        // 인트로 이후 첫번째 샤펠에 들어갔을때
        public void FirstChapelLoaded()
        {
            if (DataBase.Instance.introClear)
            {
                stageLoaded = true;
                return;
            }
            DataBase.Instance.CreatePlayerCharacter(Parser.Instance.startPos);
            if (daynightManager == null)
            {
                daynightManager = DaynightManager.Instance;
            }
            daynightManager.DaynightSetting();
        }

        public void TestLoaded()
        {
            DataBase.Instance.ResetGameData();
            DataBase.Instance.CreatePlayerCharacter(Parser.Instance.introPos);
            WorldTime.WorldTime.Instance.StartWorldTime();
            if (daynightManager == null)
            {
                daynightManager = DaynightManager.Instance;
            }
            if (ingameUI == null)
            {
                ingameUI = InGameUIManager.Instance;
            }
            if (mapUI == null)
            {
                mapUI = MapUI.Instance;
            }
            InGameUIManager.Instance.UISetActive(true);

            daynightManager.DaynightSetting();
            InGameUIManager.Instance.dayDisplay.CheckDayChange();
            InGameUIManager.Instance.dayDisplay.DayDisplay();
            InputManager.Instance.SwitchActionMap("Player");
        }

        public void SwitchController(IGameState _state)
        {
            activeState = _state;
        }
        // 로드된 씬 인덱스에 따라서 뭔가 해줘야할때 여기서 해준다.
        public void StateCheck(string sceneName)
        {
            switch (sceneName)
            {
                case "Title":
                    titleLoaded = true;       // 2) 그 다음 플래그 세움
                    SwitchController(new Title(this)); // 3) 상태를 Title로 명시 전환
                    TitleLoaded();
                    break;
                case "Gameover":
                    gameoverLoaded = true;
                    GameoverLoaded();
                    break;
                case "Ending":
                    endingLoaded = true;
                    GameoverLoaded();
                    break;
                case "DemoEnding":
                    endingLoaded = true;
                    GameoverLoaded();
                    break;
                case "EmptyChapel1001":
                    FirstChapelLoaded();
                    break;
                case "Test":
                    TestLoaded();
                    break;
                default:
                    stageLoaded = true;             
                    break;
            }
        }
    }
}



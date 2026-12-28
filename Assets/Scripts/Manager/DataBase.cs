using Asset.Scripts.Manager;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class DataBase : Singleton<DataBase>
{
    public string LastSaveError { get; private set; }
    public string LastLoadError { get; private set; }

    private bool lastDayTransitionRequested;
    private Coroutine lastDaySequence;

    [HideInInspector] public PlayerController playerController;
    [HideInInspector] public StatsManager statsManager;
    [HideInInspector] public Animator animator;
    [HideInInspector] public ReviveController reviveController;
    [HideInInspector] public Stats playerStats = new Stats();
    private GameDifficulty currentDifficulty = GameDifficulty.Normal;
    public GameDifficulty CurrentDifficulty => currentDifficulty;

    public void SetDifficulty(GameDifficulty difficulty)
    {
        currentDifficulty = DifficultySettings.Normalize(difficulty);
    }
    // 다음 레벨에 필요한 소울 = 최대 보유 가능한 소울 (maxSoul)
    [HideInInspector] public RequiredExp nextExp;
    // 소울 관련 변수
    [HideInInspector] public int maxSoul;
    [HideInInspector] public int currentSoul;

    // 캐릭터 이름
    [HideInInspector] public string currentCharacterName;
    // 플레이어 인벤토리 정보 저장
    [HideInInspector] public Dictionary<int, Item> inventoryItems = new Dictionary<int, Item>();
    // 게임 중 조작한 인터렉션 정보. 한번 조작이 끝난 인터렉션은 json에 저장해서 비활성화시킨다.
    [Header("인터렉션 정보")]
    public List<Interaction> interactions = new List<Interaction>();
    [Header("벽 파괴 상태")]
    public Dictionary<int, bool> destroyedWalls = new Dictionary<int, bool>();
    [Header("보스 처치 상태")]
    public Dictionary<string, bool> defeatedBosses = new Dictionary<string, bool>();
    [Header("웨이브 클리어 상태")]
    public Dictionary<string, bool> clearedWaves = new Dictionary<string, bool>();
    [Header("상점 개방 상태")]
    public Dictionary<string, bool> openedShops = new Dictionary<string, bool>();
    [Header("공격 트리거 상태")]
    public Dictionary<int, bool> triggeredMovers = new Dictionary<int, bool>();
    [Header("시청 완료 튜토리얼 ID")]
    public HashSet<string> shownTutorialIds = new HashSet<string>();

    public bool HasShownTutorial(string tutorialId)
    {
        return !string.IsNullOrEmpty(tutorialId) &&
               shownTutorialIds != null &&
               shownTutorialIds.Contains(tutorialId);
    }

    public void MarkTutorialShown(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId))
        {
            return;
        }

        if (shownTutorialIds == null)
        {
            shownTutorialIds = new HashSet<string>();
        }

        shownTutorialIds.Add(tutorialId);
    }


    [SerializeField] public EffectManager effectManager;
    [SerializeField] public StaminaManager staminaManager;
    [HideInInspector] public bool interactionInputable;
    [HideInInspector] public bool inputInteraction;

    [Header("현재 장비")]
    public Item equippedWeapon;
    public Item subEquippedWeapon; // 보조무기 슬롯 (없으면 null 또는 itemId == 0)
    public Item[] equippedBible;
    public Magic[] currentMagic;

    public event Action<Item, Item> OnWeaponChanged;

    public bool HasSubWeapon => subEquippedWeapon != null && subEquippedWeapon.itemId != 0;
    [Header("Bible Magic Level 정보")]
    public Dictionary<int, int> bibleLevels = new Dictionary<int, int>(); // bibleId(itemId), currentLevel
    [Header("Weapon Level 정보")]
    public Dictionary<int, int> weaponLevels = new Dictionary<int, int>(); // weaponId(itemId), currentLevel
    // body 아이템 획득 정보 (itemId, 획득 개수)
    [HideInInspector] public Dictionary<int, int> bodyItemCounts = new Dictionary<int, int>();
    // 새로 추가: "한 번 주워서 현재는 비활성" 상태인 바디 아이템 ID 집합
    // (구버전 세이브엔 없음 → 로드시 null이면 비어있는 집합으로)
    private HashSet<int> consumedBodyItemIds = new HashSet<int>();

    [Header ("특수 능력 활성화 여부")]
    public bool activateSPInterval = false;
    public bool activateCastingTime = false;
    public bool activateDoubleJump = false;
    public bool activateDash = false;
    public bool activateAirDash = false;
    public bool activateJumpDash = false;
    public bool activateStaminaInterval = false;
    public bool activateLamp = false;
    public bool activateBreakWall = false;
    public bool activateRevive = false;
    public bool activateImmotalKill = false;
    [Header("특수 능력 적용 비율")]
    public float spIntervalRatio;
    public float castingTimeRatio;
    public float dashCostDownRatio;
    [Header("Transmission System")]
    public bool transmissionActive = false; // transmission 활성화 조건
    [Header("현재 플레이어 상태")]
    public bool isPlayerDead = false;
    public bool isPlayerImmotal = false;
    public bool isInputBlocked = false;
    public bool isInteractionInput = false;
    public bool hasReviveToday = false; // 오늘 부활 효과를 보유했는지 여부
    public int lastReviveDay = -1; // 마지막으로 부활 효과를 받은 날

    [Header("입력해야하는 상수")]
    [SerializeField] public bool demo;
    // SP 리젠 시간 간격
    [SerializeField] public float spRegeneInterval;
    // 에녹 대쉬 코스트
    [SerializeField] public int dashCostOrigin;
    // 바이블 캐스팅 타임
    [SerializeField] public float castingTime = 100f;
    // 초기 무기 id
    [SerializeField] public int initWeaponID = 13;
    // 접촉 데미지 비율
    [SerializeField] public float bodyDamageRatio = 0.2f;
    // 무기 강화 비용 (레벨당)
    [SerializeField] public int enhanceCostWeapon = 5;
    // 바이블 강화 비용 (레벨당)
    [SerializeField] public int enhanceCostBible = 10;
    // 나이트 보스 출현 여부
    [SerializeField] public bool nightBossActive;
    public bool nightBossMeet;

    [Header("테스트용")]
    [SerializeField] private bool testMode;

    //현재 샤펠의 SceneName
    public string chapelSceneName;
    // 현재 플레이어가 바라보는 방향 (씬 이동 시 사용)
    private float playerMoveDir;
    // 인트로 클리어 여부 (chapel에서의 1회성 이벤트 제어용)
    public bool introClear = false;

    private Coroutine _moveDurationCo;
    private GameObject _playerGo;
    private Rigidbody2D _playerRb;
    private Collider2D[] _playerCols;

    public void Start()
    {
        spRegeneInterval = Parser.Instance.initSPRegenInterval;
    }

    public void ResetGameData()
    {
        SetDifficulty(GameDifficulty.Normal);
        ResetLastDayTransition();
        PlayerReset();
        // 일단 인벤토리를 다 비움
        inventoryItems.Clear();
        // 바이블 슬롯 비움
        EquipBibleClear();
        if (testMode)
        {
            // 테스트 모드면 전 아이템 지급 + 테스트 스탯
            foreach (var item in Parser.Instance.itemDict.Values)
                inventoryItems.Add(item.itemId, item);
            playerStats.id = 999;
        }
        else
        {
            // 인트로 캐릭터로 세팅
            playerStats.id = Parser.Instance.introCharacterId;
        }

        // 초기 무기 장착 (테스트 모드가 아니면)
        subEquippedWeapon = null;
        if (Parser.Instance.itemDict.TryGetValue(initWeaponID, out Item _initWeapon) && !testMode)
        {
            equippedWeapon = _initWeapon;
            inventoryItems.Add(initWeaponID, equippedWeapon);
        }

        // ===== 기존 초기화 항목 =====
        introClear = false;                                   // 인트로 플래그 초기화 :contentReference[oaicite:2]{index=2}
        destroyedWalls.Clear();                               // 파괴 벽 초기화 :contentReference[oaicite:3]{index=3}
        triggeredMovers.Clear();                              // 트리거 무버 초기화 :contentReference[oaicite:4]{index=4}
        bodyItemCounts.Clear();                               // 바디 아이템 수량 초기화 :contentReference[oaicite:5]{index=5}
        bibleLevels.Clear();                                  // 바이블 레벨 초기화 :contentReference[oaicite:6]{index=6}
        weaponLevels.Clear();                                 // 무기 레벨 초기화 :contentReference[oaicite:7]{index=7}
        if (staminaManager != null)
        {
            // 시작 스태미너: 포인트 1, 게이지 100 (디자인에 맞게 조정 가능)
            staminaManager.SetStaminaData(0, 0);   // ← 값 실제 초기화
            staminaManager.StaminaRegenSetting();    // ← 리젠 간격도 플래그에 맞춰 재설정
        }

        // ===== 새로 추가되는 ‘진행 상태’ 초기화(누락 보완) =====
        interactions.Clear();                                 // 인터랙션 기록 초기화 (세이브에 포함됨) :contentReference[oaicite:9]{index=9}
        defeatedBosses.Clear();                               // 보스 처치 목록 초기화 :contentReference[oaicite:10]{index=10}
        clearedWaves.Clear();                                 // 웨이브 클리어 목록 초기화 :contentReference[oaicite:11]{index=11}
        openedShops.Clear();                                  // 상점 개방 목록 초기화 :contentReference[oaicite:12]{index=12}
        if (shownTutorialIds == null)
            shownTutorialIds = new HashSet<string>();
        else
            shownTutorialIds.Clear();

        transmissionActive = false;                           // 전송 시스템 비활성화 :contentReference[oaicite:13]{index=13}
        nightBossMeet = false;                                // 나이트 보스 조우 플래그 초기화 :contentReference[oaicite:14]{index=14}

        currentSoul = 0;                                      // 소울 보유량 초기화(세이브 대상) :contentReference[oaicite:15]{index=15}
        hasReviveToday = false;                               // 부활 오늘 여부 초기화 :contentReference[oaicite:16]{index=16}
        lastReviveDay = -1;                                   // 마지막 부활 일자 초기화 :contentReference[oaicite:17]{index=17}

        // ===== 능력/버프/런타임 플래그 리셋 =====
        // (장비/인벤토리로 다시 활성화되도록 전부 false로)
        activateSPInterval = false;
        activateCastingTime = false;
        activateDoubleJump = false;
        activateDash = false;
        activateAirDash = false;
        activateJumpDash = false;
        activateStaminaInterval = false;
        activateLamp = false;
        activateBreakWall = false;
        activateRevive = false;
        activateImmotalKill = false;                      // 특수 능력 전부 해제 :contentReference[oaicite:18]{index=18}

        isPlayerImmotal = false;                            // 런타임 상태 리셋(무적, 입력 등) :contentReference[oaicite:19]{index=19}
        isInputBlocked = false;
        isInteractionInput = false;

        // chapelSceneName은 GameStateManager.ResetGame()에서 이미 null로 클리어됨
        // (이중 초기화 방지; 유지 원하면 여기서도 null 처리 가능)
        // DataBase.Instance.chapelSceneName = null;           // :contentReference[oaicite:20]{index=20}
    }


    public void PlayerReset()
    {
        if (BibleRuntime.Current) BibleRuntime.Current.Clear();
        ClearPrayerAndSacrifice();
        // 스탯 초기화
        playerStats = new Stats();
        playerStats.id = Parser.Instance.startCharacterId;
        playerStats.level = 1;
        spRegeneInterval = Parser.Instance.initSPRegenInterval;
        isPlayerDead = false;
    }
    // 장착 정보 클리어 (배열 초기화)
    public void EquipBibleClear()
    {
        equippedBible = new Item[4];
        for(int i = 0; i < equippedBible.Length; i++)
        {
            equippedBible[i] = new Item();
        }
        // 장비하고 있는 바이블을 제거하고 현재 마법 정보도 초기화한다.
        currentMagic = new Magic[4];
        for (int i = 0; i < currentMagic.Length; i++)
        {
            currentMagic[i] = new Magic();
        }
    }
    public void SaveToJson()
    {
        TrySaveToJson(SaveSlotManager.ActiveSlot);
    }

    public bool TrySaveToJson()
    {
        return TrySaveToJson(SaveSlotManager.ActiveSlot);
    }

    public bool TrySaveToJson(int slot)
    {
        LastSaveError = null;
        if (!SaveSlotManager.IsValidSlot(slot))
        {
            LastSaveError = $"유효하지 않은 세이브 슬롯입니다: {slot}";
            return false;
        }

        PendingSaveFile gamePending = default;
        PendingSaveFile mapPending = default;
        try
        {
            SaveData savedata = CreateSaveData();
            string baseName = SaveSlotManager.GetGameDataBaseName(slot);
#if UNITY_EDITOR
            if (!Serializer.TryPrepareSave(baseName, savedata, out gamePending, out string gameError))
#else
            if (!SecureSerializer.TryPrepareSave(baseName, savedata, out gamePending, out string gameError))
#endif
            {
                LastSaveError = gameError;
                return false;
            }

            if (MapManager.Instance == null)
            {
                SaveFileTransaction.Discard(gamePending);
                LastSaveError = "MapManager를 찾을 수 없습니다.";
                return false;
            }

            if (!MapManager.Instance.TryPrepareMapSave(slot, out mapPending, out string mapError))
            {
                SaveFileTransaction.Discard(gamePending);
                LastSaveError = mapError;
                return false;
            }

            if (!SaveFileTransaction.TryCommit(
                new[] { gamePending, mapPending },
                out string commitError))
            {
                LastSaveError = commitError;
                return false;
            }

            SaveSlotManager.SetActiveSlot(slot);
            MapManager.Instance.RefreshRuntimeCache();
            return true;
        }
        catch (Exception exception)
        {
            SaveFileTransaction.Discard(gamePending);
            SaveFileTransaction.Discard(mapPending);
            LastSaveError = exception.Message;
            Debug.LogError($"슬롯 {slot} 저장 실패: {exception}");
            return false;
        }
    }

    private SaveData CreateSaveData()
    {
        SaveData savedata = new SaveData();
        savedata.saveDifficulty = (int)CurrentDifficulty;
        savedata.saveCurrentSoul = currentSoul;
        savedata.saveCharacterId = playerStats.id;
        savedata.saveCurrentLevel = playerStats.level;
        savedata.saveInventoryItems = DataUtils.ToList(inventoryItems);
        savedata.saveEquipedWeapon = equippedWeapon;
        savedata.saveSubWeapon = subEquippedWeapon;
        savedata.saveEquipedBible = equippedBible;
        savedata.saveCurrentMagic = currentMagic;
        savedata.saveCurrentTime = WorldTime.WorldTime.Instance.currentTime;
        savedata.saveCurrentHour = WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours;
        savedata.saveChapelSceneName = chapelSceneName;
        savedata.saveIntroClear = introClear;
        savedata.saveInteractions = interactions;
        savedata.saveTransmissionActive = transmissionActive;
        savedata.saveNightBossMeet = nightBossMeet;
        // 벽 파괴 정보 변환
        savedata.saveDestroyedWalls = new List<WallData>();
        if (destroyedWalls != null)
        {
            foreach (var wall in destroyedWalls)
            {
                savedata.saveDestroyedWalls.Add(new WallData(wall.Key, wall.Value));
            }
        }
        savedata.saveBodyItemCounts = new List<BodyItemData>();

        if (bodyItemCounts != null)
        {
            foreach (var bodyItem in bodyItemCounts)
            {
                savedata.saveBodyItemCounts.Add(new BodyItemData(bodyItem.Key, bodyItem.Value));
            }
        }
        savedata.saveConsumedBodyItems = new List<int>(consumedBodyItemIds);
        savedata.saveHasReviveToday = hasReviveToday;
        savedata.saveLastReviveDay = lastReviveDay;
        // 스테미너 저장
        if (staminaManager != null)
        {
            savedata.saveMaxStaminaPoints = staminaManager.maxStaminaPoints;
            savedata.saveCurrentStaminaGauge = staminaManager.currentStaminaGauge;
        }
        // 보스 처치 정보 변환
        savedata.saveDefeatedBosses = new List<BossData>();
        if (defeatedBosses != null)
        {
            foreach (var boss in defeatedBosses)
            {
                savedata.saveDefeatedBosses.Add(new BossData(boss.Key, boss.Value));
            }
        }
        savedata.saveClearedWaves = new List<WaveClearData>();
        if (clearedWaves != null)
        {
            foreach (var kv in clearedWaves)
                savedata.saveClearedWaves.Add(new WaveClearData(kv.Key, kv.Value));
        }
        savedata.saveOpenedShops = new List<ShopData>();
        if (openedShops != null)
        {
            foreach(var shop in openedShops)
            {
                savedata.saveOpenedShops.Add(new ShopData(shop.Key, shop.Value));
            }
        }
        savedata.saveBibleLevels = new List<BibleLevelData>();
        if (bibleLevels != null)
        {
            foreach (var bibleLevel in bibleLevels)
            {
                savedata.saveBibleLevels.Add(new BibleLevelData(bibleLevel.Key, bibleLevel.Value));
            }
        }
        savedata.saveWeaponLevels = new List<WeaponLevelData>();
        if (weaponLevels != null)
        {
            foreach (var weaponLevel in weaponLevels)
            {
                savedata.saveWeaponLevels.Add(new WeaponLevelData(weaponLevel.Key, weaponLevel.Value));
            }
        }
        savedata.saveTriggeredMovers = new List<TriggerMoverData>();
        if (triggeredMovers != null)
        {
            foreach (var trigger in triggeredMovers)
            {
                savedata.saveTriggeredMovers.Add(new TriggerMoverData(trigger.Key, trigger.Value));
            }
        }
        savedata.saveShownTutorialIds = shownTutorialIds != null
            ? new List<string>(shownTutorialIds)
            : new List<string>();
        return savedata;
    }

    public void LoadFromJson()
    {
        TryLoadFromJson(SaveSlotManager.ActiveSlot);
    }

    public bool TryLoadFromJson()
    {
        return TryLoadFromJson(SaveSlotManager.ActiveSlot);
    }

    public bool TryLoadFromJson(int slot)
    {
        LastLoadError = null;
        if (!SaveSlotManager.IsValidSlot(slot))
        {
            LastLoadError = $"유효하지 않은 세이브 슬롯입니다: {slot}";
            return false;
        }

        string baseName = SaveSlotManager.GetGameDataBaseName(slot);
        SaveSlotManager.RecoverSlot(slot);
#if UNITY_EDITOR
        bool loaded = Serializer.TryLoad(baseName, out SaveData savedata, out string loadError);
#else
        bool loaded = SecureSerializer.TryLoad(baseName, out SaveData savedata, out string loadError);
#endif
        if (!loaded || savedata == null)
        {
            LastLoadError = loadError ?? "세이브 데이터를 불러올 수 없습니다.";
            Debug.LogError($"슬롯 {slot} 로드 실패: {LastLoadError}");
            return false;
        }

        try
        {
            ApplySaveData(savedata);
            ResetLastDayTransition();
            SaveSlotManager.SetActiveSlot(slot);

            if (MapManager.Instance != null &&
                !MapManager.Instance.TryLoadMapData(slot, out string mapError))
            {
                // 게임 데이터가 정상이라면 손상된/없는 맵은 빈 맵으로 시작할 수 있다.
                Debug.LogWarning($"슬롯 {slot} 맵 데이터 로드 실패. 빈 맵으로 계속합니다: {mapError}");
            }

            return true;
        }
        catch (Exception exception)
        {
            LastLoadError = exception.Message;
            Debug.LogError($"슬롯 {slot} 데이터 적용 실패: {exception}");
            return false;
        }
    }

    private void ApplySaveData(SaveData savedata)
    {
        if (BibleRuntime.Current) BibleRuntime.Current.Clear();
        ClearPrayerAndSacrifice();
        SetDifficulty((GameDifficulty)savedata.saveDifficulty);
        currentSoul = savedata.saveCurrentSoul;
        playerStats.id = savedata.saveCharacterId;
        playerStats.level = savedata.saveCurrentLevel;
        inventoryItems = savedata.saveInventoryItems != null
            ? DataUtils.ToDictionary(savedata.saveInventoryItems, s => s.itemId)
            : new Dictionary<int, Item>();
        equippedWeapon = savedata.saveEquipedWeapon;
        subEquippedWeapon = savedata.saveSubWeapon != null && savedata.saveSubWeapon.itemId != 0
            ? savedata.saveSubWeapon
            : null;
        equippedBible = savedata.saveEquipedBible ?? new Item[4];
        currentMagic = savedata.saveCurrentMagic ?? new Magic[4];
        introClear = savedata.saveIntroClear;
        interactions = savedata.saveInteractions ?? new List<Interaction>();
        transmissionActive = savedata.saveTransmissionActive;
        nightBossMeet = savedata.saveNightBossMeet;
        WorldTime.WorldTime.Instance.currentTime = savedata.saveCurrentTime;
        WorldTime.WorldTime.Instance.currentTime.timeSpan = TimeSpan.FromHours(savedata.saveCurrentHour);
        WorldTime.WorldTime.Instance.TimezoneSetting();
        chapelSceneName = savedata.saveChapelSceneName;
        // 벽 파괴 정보를 Dictionary로 변환
        destroyedWalls = new Dictionary<int, bool>();
        if (savedata.saveDestroyedWalls != null)
        {
            foreach (var wall in savedata.saveDestroyedWalls)
            {
                destroyedWalls[wall.wallId] = wall.isDestroyed;
            }
        }
        // body 아이템 정보를 Dictionary로 변환
        bodyItemCounts = new Dictionary<int, int>();
        if (savedata.saveBodyItemCounts != null)
        {
            foreach (var bodyItem in savedata.saveBodyItemCounts)
            {
                bodyItemCounts[bodyItem.itemId] = bodyItem.count;
            }
        }
        consumedBodyItemIds = new HashSet<int>(
        savedata.saveConsumedBodyItems ?? new List<int>()
        );
        hasReviveToday = savedata.saveHasReviveToday;
        lastReviveDay = savedata.saveLastReviveDay;
        // 스테미너 로드
        if (staminaManager != null)
        {
            staminaManager.SetStaminaData(savedata.saveMaxStaminaPoints, savedata.saveCurrentStaminaGauge);
        }
        // 보스 처치 정보를 Dictionary로 변환
        defeatedBosses = new Dictionary<string, bool>();
        if (savedata.saveDefeatedBosses != null)
        {
            foreach (var boss in savedata.saveDefeatedBosses)
            {
                defeatedBosses[boss.bossId] = boss.isDefeated;
            }
        }
        clearedWaves = new Dictionary<string, bool>();
        if (savedata.saveClearedWaves != null)
        {
            foreach (var w in savedata.saveClearedWaves)
                clearedWaves[w.sceneName] = w.isCleared;
        }
        // 샵 오픈 상태를 Dictionary로 변환
        openedShops = new Dictionary<string, bool>();
        if (savedata.saveOpenedShops != null)
        {
            foreach (var shop in savedata.saveOpenedShops)
            {
                openedShops[shop.shopId] = shop.isOpened;
            }
        }

        bibleLevels = new Dictionary<int, int>();
        if (savedata.saveBibleLevels != null)
        {
            foreach (var bibleLevel in savedata.saveBibleLevels)
            {
                bibleLevels[bibleLevel.bibleId] = bibleLevel.currentLevel;
            }
        }
        // 기존 세이브의 saveCurrentMagic 값이 오래된 CSV 수치를 들고 있을 수 있으므로,
        // 로드 직후 장착 바이블과 바이블 레벨을 기준으로 currentMagic을 마스터 데이터에서 재생성한다.
        RefreshCurrentMagicFromMasterAfterLoad();
        weaponLevels = new Dictionary<int, int>();
        if (savedata.saveWeaponLevels != null)
        {
            foreach (var weaponLevel in savedata.saveWeaponLevels)
            {
                weaponLevels[weaponLevel.weaponId] = weaponLevel.currentLevel;
            }
        }
        triggeredMovers = new Dictionary<int, bool>();
        if (savedata.saveTriggeredMovers != null)
        {
            foreach (var trigger in savedata.saveTriggeredMovers)
            {
                triggeredMovers[trigger.triggerId] = trigger.isActivated;
            }
        }
        shownTutorialIds = savedata.saveShownTutorialIds != null
            ? new HashSet<string>(savedata.saveShownTutorialIds)
            : new HashSet<string>();
        MigrateSavedRuntimeDataFromMaster();
        // 로드 후 UI 동기화 (게임 시작 시 부활 효과가 있다면 아이콘 표시)
        StartCoroutine(SyncReviveUIAfterLoad());
    }
    private void MigrateSavedRuntimeDataFromMaster()
    {
        RefreshSavedItemsFromMaster();
        RefreshCurrentMagicFromMasterAfterLoad();
    }
    private void RefreshSavedItemsFromMaster()
    {
        // 1) 인벤토리 Item 전체를 Item.csv 마스터 데이터 기준으로 갱신한다.
        // 기존 코드는 itemName / itemDesc만 갱신했기 때문에,
        // itemAtk, itemDef, itemMaxHp, itemMaxSp, itemSubType 등 CSV 변경이 기존 세이브에 남을 수 있었다.
        if (inventoryItems != null)
        {
            var keys = new List<int>(inventoryItems.Keys);
            foreach (var id in keys)
            {
                if (Parser.Instance.TryGetItemById(id, out var masterItem))
                {
                    inventoryItems[id] = masterItem;
                }
            }
        }

        // 2) 장착 무기(주무기/보조무기)도 Item.csv 마스터 데이터 기준으로 갱신한다.
        if (equippedWeapon != null && equippedWeapon.itemId != 0)
        {
            if (Parser.Instance.TryGetItemById(equippedWeapon.itemId, out var masterWeapon))
            {
                equippedWeapon = masterWeapon;
            }
        }

        if (subEquippedWeapon != null && subEquippedWeapon.itemId != 0)
        {
            if (equippedWeapon != null && subEquippedWeapon.itemId == equippedWeapon.itemId)
            {
                subEquippedWeapon = null;
            }
            else if (Parser.Instance.TryGetItemById(subEquippedWeapon.itemId, out var masterSubWeapon))
            {
                subEquippedWeapon = masterSubWeapon;
            }
        }
        else
        {
            subEquippedWeapon = null;
        }

        // 3) 장착 바이블도 Item.csv 마스터 데이터 기준으로 갱신한다.
        if (equippedBible != null)
        {
            for (int i = 0; i < equippedBible.Length; i++)
            {
                Item bible = equippedBible[i];

                if (bible == null || bible.itemId == 0)
                {
                    equippedBible[i] = new Item();
                    continue;
                }

                if (Parser.Instance.TryGetItemById(bible.itemId, out var masterBible))
                {
                    equippedBible[i] = masterBible;
                }
            }
        }
    }
    private void RefreshCurrentMagicFromMasterAfterLoad()
    {
        // currentMagic은 저장 데이터라기보다 equippedBible + bibleLevels에서 계산 가능한 파생 데이터다.
        // 기존 세이브에 저장된 Magic 수치가 오래된 Magic.csv 값을 들고 있을 수 있으므로,
        // 로드 직후 항상 마스터 Magic.csv 기준으로 재생성한다.
        if (equippedBible == null)
            return;

        if (currentMagic == null || currentMagic.Length != equippedBible.Length)
        {
            currentMagic = new Magic[equippedBible.Length];
        }

        for (int i = 0; i < equippedBible.Length; i++)
        {
            Item bible = equippedBible[i];

            if (bible == null || bible.itemId == 0)
            {
                currentMagic[i] = new Magic();
                continue;
            }

            int currentLevel = GetBibleLevel(bible.itemId);

            if (Parser.Instance.magicsDict.TryGetValue((bible.itemId, currentLevel), out Magic masterMagic))
            {
                currentMagic[i] = masterMagic;
            }
            else if (Parser.Instance.magicsDict.TryGetValue((bible.itemId, 1), out Magic defaultMagic))
            {
                currentMagic[i] = defaultMagic;
            }
            else
            {
                currentMagic[i] = new Magic();
            }
        }
    }
    public GameObject CreatePlayerCharacterReturn(Vector2 _startPos)
    {
        CreatePlayerCharacter(_startPos);
        return _playerGo;
    }
    // 캐릭터 생성 시 필요한 로직
    public void CreatePlayerCharacter(Vector2 _startPos)
    {
        CharacterInfo info;
        if (Parser.Instance.characterInfosDict.TryGetValue(playerStats.id, out info))
        {
            GameObject player = Instantiate(Resources.Load(info.prefabPath), _startPos, Quaternion.identity) as GameObject;

            _playerGo = player;
            _playerRb = player.GetComponent<Rigidbody2D>();
            _playerCols = player.GetComponentsInChildren<Collider2D>(true);

            // 이하 기존 캐싱 로직 그대로
            if (player.TryGetComponent(out PlayerController _controller))
            {
                playerController = _controller;
                InputManager.Instance.pc = playerController;
                playerController.castTime = castingTime;
            }
            if (player.TryGetComponent(out StatsManager _stats))
            {
                statsManager = _stats;
                PlayerStatsSetting();
                ForwardToStats();
            }
            if (player.transform.GetChild(0).TryGetComponent(out Animator _ani))
            {
                animator = _ani;
                InputManager.Instance.animator = animator;
            }
            if (player.TryGetComponent(out ReviveController _revive))
            {
                reviveController = _revive;
            }

            currentCharacterName = info.characterName;
            EquipWeapon(equippedWeapon);
            ChangeAnimationLayer();
            EquipStone();
        }
    }
    public void SetPlayerPhysicsEnabled(bool enabled, bool resetVelocity)
    {
        if (_playerGo == null) return;

        // 콜라이더 먼저 끄고/켜서 트리거/충돌 이벤트 경합을 줄임
        if (_playerCols != null)
        {
            foreach (var c in _playerCols)
                if (c != null) c.enabled = enabled;
        }

        if (_playerRb != null)
        {
            _playerRb.simulated = enabled;
            if (resetVelocity)
            {
                _playerRb.linearVelocity = Vector2.zero;
                _playerRb.angularVelocity = 0f;
            }
        }

        if (playerController != null && !enabled)
            playerController.inputmove = 0f;
    }
    // playerStats.currentHp가 0보다 작으면 데이터가 생성되지 않은 첫번째라고 가정.
    public void PlayerStatsSetting()
    {
        SetBaseStats();
        ApplyBodyItemEffects(); // body 아이템 효과 적용
        if (playerStats.currentHp <= 0)
        {
            playerStats.currentHp = playerStats.maxHp;
            playerStats.currentSp = playerStats.maxSp;
        }
        DashCostSetting();
        GetMaxSoul();
    }
    public void ApplyBodyItemEffects()
    {
        foreach (var bodyItem in bodyItemCounts)
        {
            int itemId = bodyItem.Key;
            int count = bodyItem.Value;

            if (Parser.Instance.itemDict.TryGetValue(itemId, out Item item))
            {
                // 획득 개수만큼 효과 적용
                playerStats.maxHp += item.itemMaxHp * count;
                playerStats.maxSp += item.itemMaxSp * count;
            }
        }
    }

    public void AddBodyItem(int itemId)
    {
        if (bodyItemCounts.ContainsKey(itemId))
        {
            bodyItemCounts[itemId]++;
            Debug.Log($"Body Item 증가: ID {itemId}, 개수: {bodyItemCounts[itemId]}");
        }
        else
        {
            bodyItemCounts[itemId] = 1;
            Debug.Log($"Body Item 신규 추가: ID {itemId}, 개수: 1");
        }

        Debug.Log($"현재 bodyItemCounts 전체 개수: {bodyItemCounts.Count}");
    }
    public bool IsBodyItemAvailable(int id)
    {
        return !consumedBodyItemIds.Contains(id);
    }
    public void MarkBodyItemPicked(int id)
    {
        // 누계는 기존 방식 유지 (호환)
        if (!bodyItemCounts.ContainsKey(id)) bodyItemCounts[id] = 0;
        bodyItemCounts[id]++;

        // 현재 세션에서 비활성 처리
        consumedBodyItemIds.Add(id);
    }

    // Temporary modifiers are never serialized. Recompute them on fresh base/weapon stats.
    private bool sacrificeActive;
    private float sacrificeAtkRatio, sacrificeDefRatio, sacrificeMpRatio;
    private int sacrificeAtk, sacrificeDef, sacrificeMp;

    public void BeginSacrifice(float atkRatio, float defRatio, float mpRatio)
    {
        if (sacrificeActive) return;
        sacrificeActive = true;
        sacrificeAtkRatio = atkRatio;
        sacrificeDefRatio = defRatio;
        sacrificeMpRatio = mpRatio;
        ApplySacrificeBonuses();
    }

    private void ApplySacrificeBonuses()
    {
        if (!sacrificeActive) return;
        sacrificeAtk = Mathf.RoundToInt(playerStats.atk * sacrificeAtkRatio);
        sacrificeDef = Mathf.Min(playerStats.def, Mathf.RoundToInt(playerStats.def * sacrificeDefRatio));
        sacrificeMp = Mathf.RoundToInt(playerStats.mp * sacrificeMpRatio);
        CalculateAtk(sacrificeAtk);
        CalculateDef(-sacrificeDef);
        CalculateMp(sacrificeMp);
    }

    private void RemoveSacrificeBonuses()
    {
        if (!sacrificeActive) return;
        CalculateAtk(-sacrificeAtk);
        CalculateDef(sacrificeDef);
        CalculateMp(-sacrificeMp);
        sacrificeAtk = sacrificeDef = sacrificeMp = 0;
    }

    public void EndSacrifice()
    {
        if (!sacrificeActive) return;
        RemoveSacrificeBonuses();
        sacrificeActive = false;
        if (InGameUIManager.HasInstance && InGameUIManager.Instance != null)
            InGameUIManager.Instance.ShowExileIcon(false);
    }

    public void ClearPrayerAndSacrifice()
    {
        if (effectManager != null)
        {
            effectManager.RemoveEffect(EffectType.Heal);
            effectManager.RemoveEffect(EffectType.RiskBoost);
        }
        EndSacrifice();
    }

    public void SetBaseStats()
    {
        // current값은 세팅하지않음.
        if (Parser.Instance.statsDict.TryGetValue((playerStats.id, playerStats.level), out Stats statData))
        {
            playerStats.atk = statData.atk;
            playerStats.def = statData.def;
            playerStats.mp = statData.mp;
            playerStats.maxHp = statData.maxHp;
            playerStats.maxSp = statData.maxSp;
            ApplySacrificeBonuses();
        }
    }
    // playerStats를 생성된 캐릭터 인스턴스의 statsManager로 복사
    public void ForwardToStats()
    {
        statsManager.stats.id = playerStats.id;
        statsManager.stats.level = playerStats.level;
        statsManager.stats.atk = playerStats.atk;
        statsManager.stats.def = playerStats.def;
        statsManager.stats.mp = playerStats.mp;
        statsManager.stats.maxHp = playerStats.maxHp;
        statsManager.stats.maxSp = playerStats.maxSp;
        statsManager.stats.currentHp = playerStats.currentHp;
        statsManager.stats.currentSp = playerStats.currentSp;
    }
    public void ForwardFromStats()
    {
        playerStats.id = statsManager.stats.id;
        playerStats.level = statsManager.stats.level;
        playerStats.atk = statsManager.stats.atk;
        playerStats.def = statsManager.stats.def;
        playerStats.mp = statsManager.stats.mp;
        playerStats.maxHp = statsManager.stats.maxHp;
        playerStats.maxSp = statsManager.stats.maxSp;
        playerStats.currentHp = statsManager.stats.currentHp;
        playerStats.currentSp = statsManager.stats.currentSp;
    }
    public void SaveToDataBase()
    {
        if (playerController != null)
        {
            // 캐릭터 방향 저장
            playerMoveDir = playerController.transform.localScale.x;
        }
        if (statsManager != null)
        {
            // 캐릭터 스탯 저장
            ForwardFromStats();
        }
    }
    public void LoadFromDataBase()
    {
        if (playerController != null)
        {
            // 캐릭터 방향 세팅
            playerController.transform.localScale = new Vector2(playerMoveDir, 1f);
        }
        if (statsManager != null)
        {
            ForwardToStats();
        }
    }
    public void GetMaxSoul()
    {
        if(Parser.Instance.expsDict.TryGetValue(playerStats.level, out RequiredExp _exp))
        {
            nextExp = _exp;
            maxSoul = nextExp.requiredExp;
        }
    }
    
    public bool LevelUpCheck()
    {
        if (currentSoul >= maxSoul)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
    // 레벨업은 INN에서만 이루어지므로, statsManage에 바로 갱신할수없다. INN에서 나올때 CreateCharacter를 거쳐서 자동적으로 반영된다.
    public void LevelUp()
    {
        playerStats.level += 1;
        currentSoul = 0;
        GetMaxSoul();
        if (SteamAchievementManager.I != null)
        {
            SteamAchievementManager.I.UpdateLevel(playerStats.level);
        }
    }

    public void SPRegenSetting()
    {
        if (statsManager != null)
        {
            if (activateSPInterval)
            {
                statsManager.SwitchResenSP(false);
                statsManager.interval = spRegeneInterval * spIntervalRatio;
                statsManager.SwitchResenSP(true);
            }
        }
    }

    public void CastingTimeSetting()
    {
        if (playerController != null)
        {
            if (activateCastingTime)
            {
                playerController.castTime = castingTime * castingTimeRatio;
            }
        }
    }

    public void DashCostSetting()
    {
        if (playerController != null)
        {
            if (activateStaminaInterval)
            {
                float percent = dashCostOrigin * dashCostDownRatio;
                playerController.dashCost = (int)Mathf.Round(percent);
            }
            else
            {
                playerController.dashCost = dashCostOrigin;
            }
        }

    }

    public int HpRegene(float _hpRecoveryPercent, int _tickCount)
    {
        if (_tickCount < 1)
        {
            _tickCount = 1;
        }

        // HPRecovery는 이제 틱당 회복량이 아니라 최대 HP 대비 총 회복 비율로 사용한다.
        int totalRecovery = Mathf.RoundToInt(playerStats.maxHp * (_hpRecoveryPercent / 100f));

        // 총 회복량을 고정 틱 수로 나눈 뒤, 소수점 없이 반올림한다.
        int tickRecovery = Mathf.RoundToInt((float)totalRecovery / _tickCount);

        if (tickRecovery < 1)
        {
            tickRecovery = 1;
        }

        return tickRecovery;
    }

    public void CalculateEquipStats(Item _item, int _symbol)
    {
        RemoveSacrificeBonuses();
        // 무기에는 ATK DEF MP만 부여할 것
        CalculateAtk(_item.itemAtk * _symbol);
        CalculateDef(_item.itemDef * _symbol);
        CalculateMp(_item.itemMp * _symbol);
        ApplySacrificeBonuses();
    }

    public void CalculateSoul(int _soul)
    {
        currentSoul += _soul;
        if (currentSoul < 0)
        {
            currentSoul = 0;
        }
        if(currentSoul > maxSoul)
        {
            currentSoul = maxSoul;
        }
    }
    public void CalculateAtk(int _atk)
    {
        playerStats.atk += _atk;
        if (playerStats.atk < 0)
        {
            playerStats.atk = 0;
        }
        if(statsManager != null)
        {
            statsManager.stats.atk = playerStats.atk;
        }
    }
    public void CalculateDef(int _def)
    {
        playerStats.def += _def;
        if (playerStats.def < 0)
        {
            playerStats.def = 0;
        }
        if (statsManager != null)
        {
            statsManager.stats.def = playerStats.def;
        }
    }
    public void CalculateMp(int _mp)
    {
        playerStats.mp += _mp;
        if (playerStats.mp < 0)
        {
            playerStats.mp = 0;
        }
        if (statsManager != null)
        {
            statsManager.stats.mp = playerStats.mp;
        }
    }
    public void CalculateMaxHP(int _maxHp)
    {
        playerStats.maxHp += _maxHp;
        if (playerStats.maxHp < 1)
        {
            playerStats.maxHp = 1;
        }
        if (statsManager != null)
        {
            statsManager.stats.maxHp = playerStats.maxHp;
        }
    }
    public void CalculateCurrentHp(int _hp)
    {
        if (_hp < 0 && playerStats.currentHp > 1 && BibleRuntime.Current) BibleRuntime.Current.Reveal("damage");
        playerStats.currentHp += _hp;
        if (playerStats.currentHp < 1)
        {
            playerStats.currentHp = 1;
        }
        if(playerStats.currentHp > playerStats.maxHp)
        {
            playerStats.currentHp = playerStats.maxHp;
        }
        if (statsManager != null)
        {
            statsManager.stats.currentHp = playerStats.currentHp;
        }
    }
    public void CalculateMaxSP(int _maxSp)
    {
        playerStats.maxSp += _maxSp;
        if (playerStats.maxSp < 1)
        {
            playerStats.maxSp = 1;
        }
        if (statsManager != null)
        {
            statsManager.stats.maxSp = playerStats.maxSp;
        }
    }
    public void CalculateCurrentSp(int _sp)
    {
        playerStats.currentSp += _sp;
        if (playerStats.currentSp < 1)
        {
            playerStats.currentSp = 1;
        }
        if (playerStats.currentSp > playerStats.maxSp)
        {
            playerStats.currentSp = playerStats.maxSp;
        }
        if (statsManager != null)
        {
            statsManager.stats.currentSp = playerStats.currentSp;
        }
    }
    public void FullHeal()
    {
        playerStats.currentHp = playerStats.maxHp;
        playerStats.currentSp = playerStats.maxSp;
        if (statsManager != null)
        {
            statsManager.stats.currentHp = playerStats.currentHp;
            statsManager.stats.currentSp = playerStats.currentSp;
        }
    }

    // 스테미너 관련 메서드
    public bool EnoughStamina()
    {
        return staminaManager != null ? staminaManager.EnoughStamina() : false;
    }

    public void ConsumeStamina(int staminaPoints)
    {
        staminaManager?.ConsumeStamina(staminaPoints);
    }

    public void AddMaxStaminaPoints(int points)
    {
        staminaManager?.AddMaxStaminaPoints(points);
    }

    public int GetCurrentStaminaPoints()
    {
        return staminaManager != null ? staminaManager.GetCurrentStaminaPoints() : 0;
    }

    public int GetCurrentStaminaGaugeInPoint()
    {
        return staminaManager != null ? staminaManager.GetCurrentStaminaGaugeInPoint() : 0;
    }

    // 장착한 무기에 따라서 캐릭터 애니메이션 레이어를 변경해줌
    public void ChangeAnimationLayer()
    {
        Item equip = equippedWeapon;
        if (animator == null || equip == null || equip.itemId == 0)
        {
            return;
        }
        switch (equip.itemSubType)
        {
            case EItemSubType.sword:
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.sword.ToString()), 1);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.spear.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.twohands.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.dagger.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.bow.ToString()), 0);
                animator.SetInteger("ActiveAttackLayer", animator.GetLayerIndex(EItemSubType.sword.ToString()));
                break;
            case EItemSubType.spear:
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.sword.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.spear.ToString()), 1);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.twohands.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.dagger.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.bow.ToString()), 0);
                animator.SetInteger("ActiveAttackLayer", animator.GetLayerIndex(EItemSubType.spear.ToString()));
                break;
            case EItemSubType.twohands:
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.sword.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.spear.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.twohands.ToString()), 1);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.dagger.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.bow.ToString()), 0);
                animator.SetInteger("ActiveAttackLayer", animator.GetLayerIndex(EItemSubType.twohands.ToString()));
                break;
            case EItemSubType.dagger:
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.sword.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.spear.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.twohands.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.dagger.ToString()), 1);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.bow.ToString()), 0);
                animator.SetInteger("ActiveAttackLayer", animator.GetLayerIndex(EItemSubType.dagger.ToString()));
                break;
            case EItemSubType.bow:
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.sword.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.spear.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.twohands.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.dagger.ToString()), 0);
                animator.SetLayerWeight(animator.GetLayerIndex(EItemSubType.bow.ToString()), 1);
                animator.SetInteger("ActiveAttackLayer", animator.GetLayerIndex(EItemSubType.bow.ToString()));
                break;
        }
    }
    // Weapon Level 관련 메서드
    public int GetWeaponLevel(int weaponId)
    {
        if (weaponLevels.ContainsKey(weaponId))
        {
            return weaponLevels[weaponId];
        }
        return 1; // 기본 레벨
    }

    public void SetWeaponLevel(int weaponId, int level)
    {
        weaponLevels[weaponId] = level;
    }

    public void IncreaseWeaponLevel(int weaponId)
    {
        if (weaponLevels.ContainsKey(weaponId))
        {
            weaponLevels[weaponId]++;
        }
        else
        {
            weaponLevels[weaponId] = 2; // 1에서 2로 증가
        }
    }
    private static int ApplyWeaponAtkMultiplier(int baseAtk, int weaponAtkPercent)
    {
        if (weaponAtkPercent <= 0)
        {
            return Mathf.Max(0, baseAtk);
        }
        return Mathf.Max(1, Mathf.RoundToInt(baseAtk * (weaponAtkPercent / 100f)));
    }

    public void EquipWeapon(Item _weapon)
    {
        // 무기 슬롯은 비워둘수가 없음. 장착하려는 무기가 없으면 리턴.
        if (_weapon == null)
        {
            return;
        }
        // 현재 스탯을 저장한 후 무기만 변경해서 재계산.
        else
        {
            RemoveSacrificeBonuses();
            if (Parser.Instance.statsDict.TryGetValue((playerStats.id, playerStats.level), out Stats statData))
            {
                playerStats.atk = statData.atk;
                playerStats.def = statData.def;
                playerStats.mp = statData.mp;
            }
            equippedWeapon = _weapon;

            // 무기 레벨에 따른 스탯 적용 (ATK는 % 배율 승산, DEF는 기존 가산 유지)
            int weaponLevel = GetWeaponLevel(_weapon.itemId);
            if (Parser.Instance.weaponDict.TryGetValue((_weapon.itemId, weaponLevel), out Weapon weaponData))
            {
                playerStats.atk = ApplyWeaponAtkMultiplier(playerStats.atk, weaponData.atkValue);
                CalculateDef(weaponData.defValue);
            }

            ApplySacrificeBonuses();
            ForwardToStats();
        }
        if (playerController != null)
        {
            if (_weapon.itemSubType == EItemSubType.bow)
            {
                playerController.EquipBow(true);
            }
            else
            {
                playerController.EquipBow(false);
            }
        }

        OnWeaponChanged?.Invoke(equippedWeapon, subEquippedWeapon);
    }

    public void EquipWeaponToMain(Item weapon)
    {
        if (weapon == null || weapon.itemId == 0)
        {
            return;
        }

        if (equippedWeapon != null && equippedWeapon.itemId == weapon.itemId)
        {
            return;
        }

        if (subEquippedWeapon != null && subEquippedWeapon.itemId == weapon.itemId)
        {
            SwapEquippedWeapon();
            return;
        }

        if (equippedWeapon != null && equippedWeapon.itemId != 0)
        {
            subEquippedWeapon = equippedWeapon;
        }

        EquipWeapon(weapon);
        ChangeAnimationLayer();
    }

    public void EquipWeaponToSlot(Item weapon, int slotIndex)
    {
        if (weapon == null || weapon.itemId == 0)
        {
            return;
        }

        if (slotIndex == 0)
        {
            if (equippedWeapon != null && equippedWeapon.itemId == weapon.itemId)
            {
                return;
            }

            if (subEquippedWeapon != null && subEquippedWeapon.itemId == weapon.itemId)
            {
                SwapEquippedWeapon();
                return;
            }

            EquipWeapon(weapon);
            ChangeAnimationLayer();
        }
        else if (slotIndex == 1)
        {
            if (equippedWeapon != null && equippedWeapon.itemId == weapon.itemId)
            {
                return;
            }

            if (subEquippedWeapon != null && subEquippedWeapon.itemId == weapon.itemId)
            {
                return;
            }

            subEquippedWeapon = weapon;
            OnWeaponChanged?.Invoke(equippedWeapon, subEquippedWeapon);
        }
    }

    public bool SwapEquippedWeapon()
    {
        if (subEquippedWeapon == null || subEquippedWeapon.itemId == 0)
        {
            return false;
        }

        Item prevMain = equippedWeapon;
        Item nextMain = subEquippedWeapon;
        subEquippedWeapon = prevMain != null && prevMain.itemId != 0 ? prevMain : null;

        EquipWeapon(nextMain);
        ChangeAnimationLayer();
        return true;
    }

    public void ClearSubWeapon()
    {
        if (subEquippedWeapon == null)
        {
            return;
        }

        subEquippedWeapon = null;
        OnWeaponChanged?.Invoke(equippedWeapon, subEquippedWeapon);
    }

    public (int newAtk, int newDef, int deltaAtk, int deltaDef) PreviewWeaponEquipStats(Item candidateWeapon)
    {
        int baseAtk = playerStats.atk;
        int baseDef = playerStats.def;
        bool hasBaseStats = false;
        if (Parser.Instance != null &&
            Parser.Instance.statsDict != null &&
            Parser.Instance.statsDict.TryGetValue((playerStats.id, playerStats.level), out Stats statData))
        {
            hasBaseStats = true;
            baseAtk = statData.atk;
            baseDef = statData.def;
        }

        int curWeaponAtkPct = 100;
        int curWeaponDef = 0;
        if (equippedWeapon != null &&
            equippedWeapon.itemId != 0 &&
            Parser.Instance != null &&
            Parser.Instance.weaponDict != null &&
            Parser.Instance.weaponDict.TryGetValue((equippedWeapon.itemId, GetWeaponLevel(equippedWeapon.itemId)), out Weapon curWeaponData))
        {
            curWeaponAtkPct = curWeaponData.atkValue;
            curWeaponDef = curWeaponData.defValue;
        }

        int currentTotalAtk = hasBaseStats
            ? ApplyWeaponAtkMultiplier(baseAtk, curWeaponAtkPct)
            : playerStats.atk;
        int currentTotalDef = hasBaseStats ? Mathf.Max(0, baseDef + curWeaponDef) : playerStats.def;

        if (candidateWeapon == null || candidateWeapon.itemId == 0)
        {
            return (currentTotalAtk, currentTotalDef, 0, 0);
        }

        int candWeaponAtkPct = 100;
        int candWeaponDef = 0;
        if (Parser.Instance != null &&
            Parser.Instance.weaponDict != null &&
            Parser.Instance.weaponDict.TryGetValue((candidateWeapon.itemId, GetWeaponLevel(candidateWeapon.itemId)), out Weapon candWeaponData))
        {
            candWeaponAtkPct = candWeaponData.atkValue;
            candWeaponDef = candWeaponData.defValue;
        }

        int newAtk;
        if (hasBaseStats)
        {
            newAtk = ApplyWeaponAtkMultiplier(baseAtk, candWeaponAtkPct);
        }
        else
        {
            float estimatedBase = curWeaponAtkPct > 0 ? currentTotalAtk / (curWeaponAtkPct / 100f) : currentTotalAtk;
            newAtk = Mathf.Max(1, Mathf.RoundToInt(estimatedBase * (candWeaponAtkPct / 100f)));
        }

        int newDef = hasBaseStats
            ? Mathf.Max(0, baseDef + candWeaponDef)
            : Mathf.Max(0, currentTotalDef - curWeaponDef + candWeaponDef);

        return (newAtk, newDef, newAtk - currentTotalAtk, newDef - currentTotalDef);
    }
    public void EquipStone()
    {
        foreach(var stone in inventoryItems)
        {
            switch (stone.Value.itemSubType)
            {
                case EItemSubType.Aries:
                    //대쉬를 사용할 수 있다
                    activateDash = true;
                    break;
                case EItemSubType.Taurus:
                    //기력이 회복되는 속도가 상승 (0.75)
                    activateSPInterval = true;
                    SPRegenSetting();
                    break;
                case EItemSubType.Gemini:
                    //점프 후 한번 더 점프 가능
                    activateDoubleJump = true;
                    break;
                case EItemSubType.Cancer:
                    //마법 캐스팅 시간이 절반으로 감소
                    activateCastingTime = true;
                    CastingTimeSetting();
                    break;
                case EItemSubType.Leo:
                    //대쉬 게이지 회복 속도 상승
                    activateStaminaInterval = true;
                    staminaManager.EnableStaminaIntervalBoost();
                    DashCostSetting();
                    break;
                case EItemSubType.Virgo:
                    //공중에서 대쉬를 1회 사용할 수 있다
                    activateJumpDash = true;
                    animator.SetBool("airDash", true);
                    break;
                case EItemSubType.Libra:
                    //밤에 플레이어 주변을 밝게 비춘다 
                    activateLamp = true;
                    break;
                case EItemSubType.Scorpius:
                    //공격으로 특정한 벽을 부술 수 있다
                    activateBreakWall = true;
                    break;
                case EItemSubType.Sagittarius:
                    activateImmotalKill = true;
                    //황금왕에게 데미지를 입힐 수 있다
                    break;
                case EItemSubType.Capricorn:
                    //Hp 0이 되는 공격을 받을때 1로 살아남는다. (하루 1회 발동)
                    activateRevive = true;
                    if (reviveController != null)
                    {
                        reviveController.ReviveStart();
                    }
                    break;
                case EItemSubType.Aquarius:
                    //대쉬로 공중을 이동할 수 있다
                    activateAirDash = true;
                    break;
                case EItemSubType.Pisces:
                    // 맵을 볼 수 있다.
                    break;
            }
        }
    }
    // 부활 효과 관련 로직
    public void GrantReviveEffect()
    {
        if (activateRevive && !hasReviveToday && WorldTime.WorldTime.Instance.currentTime.days != lastReviveDay)
        {
            effectManager.AddEffect(new StatusEffect(EffectType.Revive, 86400f, 0f, // 24시간 지속
                () => {
                    hasReviveToday = true;
                    // UI 아이콘 표시
                    if (InGameUIManager.Instance != null)
                    {
                        InGameUIManager.Instance.ShowReviveIcon(true);
                    }
                }, // 시작 시
                null, // 틱 없음
                () => {
                    hasReviveToday = false;
                    // UI 아이콘 숨김
                    if (InGameUIManager.Instance != null)
                    {
                        InGameUIManager.Instance.ShowReviveIcon(false);
                    }
                } // 종료 시
            ));

            lastReviveDay = WorldTime.WorldTime.Instance.currentTime.days;
        }
    }
    public bool TryRevive()
    {
        if (effectManager.HasEffect(EffectType.Revive))
        {
            effectManager.RemoveEffect(EffectType.Revive);
            hasReviveToday = false;

            // UI 아이콘 즉시 숨김
            if (InGameUIManager.Instance != null)
            {
                InGameUIManager.Instance.ShowReviveIcon(false);
            }

            return true;
        }
        return false;
    }
    private IEnumerator SyncReviveUIAfterLoad()
    {
        // InGameUIManager가 초기화될 때까지 대기
        yield return new WaitUntil(() => InGameUIManager.Instance != null);
        yield return new WaitForEndOfFrame();

        // 부활 효과가 있다면 아이콘 표시
        if (effectManager.HasEffect(EffectType.Revive))
        {
            InGameUIManager.Instance.ShowReviveIcon(true);
        }
    }
    // Bible Level 관련 메서드
    public int GetBibleLevel(int bibleId)
    {
        if (bibleLevels.ContainsKey(bibleId))
        {
            return bibleLevels[bibleId];
        }
        return 1; // 기본 레벨
    }

    public void SetBibleLevel(int bibleId, int level)
    {
        bibleLevels[bibleId] = level;
    }

    public void IncreaseBibleLevel(int bibleId)
    {
        if (bibleLevels.ContainsKey(bibleId))
        {
            bibleLevels[bibleId]++;
        }
        else
        {
            bibleLevels[bibleId] = 2; // 1에서 2로 증가
        }
    }
    public void EquipBible(Item _bible, int _slot)
    {
        equippedBible[_slot] = _bible;

        // 해당 Bible의 현재 레벨을 가져오기
        int currentLevel = GetBibleLevel(_bible.itemId);

        // Dictionary에서 (magicId, level) 조합으로 Magic 찾기
        if (Parser.Instance.magicsDict.TryGetValue((_bible.itemId, currentLevel), out Magic _magic))
        {
            currentMagic[_slot] = _magic;
        }
        else
        {
            // 해당 레벨이 없으면 레벨 1로 대체
            if (Parser.Instance.magicsDict.TryGetValue((_bible.itemId, 1), out Magic _defaultMagic))
            {
                currentMagic[_slot] = _defaultMagic;
            }
        }
    }
    public void UnEquipBible(int _slot)
    {
        equippedBible[_slot] = new Item();
        currentMagic[_slot] = new Magic();
    }
    private const string SoulItemPoolName = "SoulItem";
    private const string LargeSoulItemPoolName = "SoulItem10";
    private const int LargeSoulUnit = 10;

    public void CreateSoul(Vector2 _pos, int _min, int max)
    {
        int soulAmount = Random.Range(_min, max + 1);
        if (soulAmount <= 0 || ObjectPoolManager.instance == null)
        {
            return;
        }

        bool canSpawnLarge = ObjectPoolManager.instance.HasPool(LargeSoulItemPoolName);
        int largeCount = canSpawnLarge ? soulAmount / LargeSoulUnit : 0;
        int smallCount = soulAmount - (largeCount * LargeSoulUnit);

        for (int i = 0; i < largeCount; i++)
        {
            ObjectPoolManager.instance.GetGo(LargeSoulItemPoolName, _pos);
        }
        for (int i = 0; i < smallCount; i++)
        {
            ObjectPoolManager.instance.GetGo(SoulItemPoolName, _pos);
        }
    }
    // Bible 레벨업 후 장착 중인 슬롯 갱신
    public void RefreshEquippedBibles()
    {
        for (int i = 0; i < equippedBible.Length; i++)
        {
            if (equippedBible[i].itemId != 0) // 빈 슬롯이 아닌 경우
            {
                EquipBible(equippedBible[i], i); // 다시 장착하여 레벨 갱신
            }
        }
    }

    // Bible 레벨업 메서드 (레벨업 후 자동으로 갱신)
    public void UpgradeBibleLevel(int bibleId)
    {
        IncreaseBibleLevel(bibleId);
        RefreshEquippedBibles(); // 장착 중인 Bible들 갱신
    }
    public void PlayerMoveDuration(float _dir, float _duration)
    {
        if (_moveDurationCo != null) StopCoroutine(_moveDurationCo);
        _moveDurationCo = StartCoroutine(MoveWhileDuration(_dir, _duration));
    }

    private IEnumerator MoveWhileDuration(float _dir, float _duration)
    {
        playerController.transform.localScale = new Vector2(_dir, playerController.transform.localScale.y);
        float timer = 0f;
        while(timer < _duration)
        {
            timer += Time.unscaledDeltaTime;
            if(playerController != null)
            {
                playerController.inputmove = playerController.transform.localScale.x;
            }
            yield return null;
        }
        if (playerController != null)
        {
            playerController.inputmove = 0f;
        }
    }
    public void PlayerMoveToPosition(Transform _target)
    {
        StartCoroutine(MoveToPosition(_target));
    }
    private IEnumerator MoveToPosition(Transform _target)
    {
        playerController.inputmove = 0f;
        float dir = Mathf.Sign(_target.transform.position.x - playerController.transform.position.x);
        if (!Mathf.Approximately(dir, playerController.transform.localScale.x))
        {
            playerController.transform.localScale = new Vector2(dir, 1f);
        }
        while(Vector2.Distance(playerController.transform.position, _target.position) >= 0.1)
        {
            if (playerController != null)
            {
                playerController.inputmove = playerController.transform.localScale.x;
            }
            yield return null;
        }
        if (playerController != null)
        {
            playerController.inputmove = 0f;
        }
    }
    public void SetShopOpened(string shopId)
    {
        openedShops[shopId] = true;
    }

    public bool IsShopOpened(string shopId)
    {
        return openedShops.ContainsKey(shopId) && openedShops[shopId];
    }
    // 보스 처치 기록 메서드
    public void SetBossDefeated(string bossId)
    {
        defeatedBosses[bossId] = true;
    }
    // 보스 처치 확인 메서드
    public bool IsBossDefeated(string bossId)
    {
        return defeatedBosses.ContainsKey(bossId) && defeatedBosses[bossId];
    }
    public void SetWaveCleared(string sceneName, bool cleared = true)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        clearedWaves[sceneName] = cleared;
    }

    public bool IsWaveCleared(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName)
            && clearedWaves.TryGetValue(sceneName, out bool v) && v;
    }
    // 필요 시: 전체 목록 반환
    public IReadOnlyDictionary<string, bool> GetClearedWaves() => clearedWaves;
    public void MeetNightKing()
    {
        if (nightBossActive && !nightBossMeet)
        {
            nightBossMeet = true;
        }
    }

    public void PlayerDead()
    {
        isPlayerDead = true;
    }

    public void PauseGame(bool pause)
    {
        if (pause)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }
    public void LastDay()
    {
        LastDay(false);
    }

    public void LastDay(bool skipFieldSequence)
    {
        // 팝업 콜백과 시간 루프가 겹쳐도 씬 전환은 한 번만 요청한다.
        if (lastDayTransitionRequested) return;
        lastDayTransitionRequested = true;
        WorldTime.WorldTime.Instance.TimeStop();
        lastDaySequence = StartCoroutine(ILastDaySequence(skipFieldSequence));
    }

    private void ResetLastDayTransition()
    {
        if (lastDaySequence != null)
        {
            StopCoroutine(lastDaySequence);
            lastDaySequence = null;
        }
        lastDayTransitionRequested = false;
    }

    IEnumerator ILastDaySequence(bool skipFieldSequence)
    {
        InputManager.Instance.SwitchActionMap("UI");
        InGameUIManager.Instance.UISetActive(false);
        if (!skipFieldSequence)
        {
            Time.timeScale = 0.25f;
            yield return new WaitForSeconds(GameStateManager.Instance.deathSquenceTime);
        }
        if (demo) 
        {
            // 데모일때는 데모엔딩으로 가야함
            GameStateManager.Instance.activeDemoEnd = true;
        }
        else
        {
            GameStateManager.Instance.activeLastDay = true;
        }
        // 이후 시간 정지/복원은 씬 로더가 소유한다.
        Time.timeScale = 1f;
        GameStateManager.Instance.activeState.SwitchState();
    }
    public void DemoEnd()
    {
        DemoEnd(false);
    }

    public void DemoEnd(bool skipFieldSequence)
    {
        LastDay(skipFieldSequence);
    }
    public void MarkInteractionAsCompleted(int interactionId)
    {
        if (interactionId == 0) return;

        // 이미 기록되어 있는지 확인
        var info = interactions.Find(x => x.id == interactionId);
        if (info == null)
        {
            // InteractionManager.InteractionInfoSetting(true) 와 동일 의미를 수동 반영:
            // active = true  : "이 인터렉션은 이미 사용됨"으로 간주
            // loop   = false : (안전 차원) 재사용 방지. 굳이 바꾸기 싫다면 생략 가능
            info = new Interaction();
            info.id = interactionId;
            info.active = true;   // "소비됨" 표시 (기존 로직과 의미적으로 일치)
            info.loop = false;  // 재시도 막기(선택). loop 유지하고 싶다면 이 줄은 빼도 됨.
            interactions.Add(info);
        }
        else
        {
            // 이미 있으면 "사용됨" 상태로 고정
            info.active = true;
            info.loop = false; // 선택
        }
    }
}

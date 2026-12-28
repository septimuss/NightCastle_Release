using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Globalization; // [중요] 이 네임스페이스가 반드시 필요합니다.

public static class ExtensionMethods  // string을 Enum으로 변환해주는 확장 메소드. string.ToEnum<enum 타입> 으로 사용.
{
    public static T ToEnum<T>(this string value)
    {
        if (!System.Enum.IsDefined(typeof(T), value))
            return default(T);

        return (T)System.Enum.Parse(typeof(T), value, true);
    }
    public static bool IsNull(this Object obj)
    {
        return ReferenceEquals(obj, null);
    }

    public static bool IsFakeNull(this Object obj)
    {
        return !ReferenceEquals(obj, null) && obj;
    }

    public static bool IsAssigned(this Object obj)
    {
        return obj;
    }
}
public class Parser : Singleton<Parser>, ILocalizationTarget
{
    //public static DataBase instance;
    // 아이템 목록을 ltems에 배열로 저장
    public List<Item> items = new List<Item>();
    public Dictionary<int, Item> itemDict;
    // 스탯 정보를 stats에 배열로 저장
    public List<Stats> stats = new List<Stats>();
    public Dictionary<(int, int), Stats> statsDict;

    // 플레이어 캐릭터 레벨업 정보를 exps 배열로 저장
    public List<RequiredExp> exps = new List<RequiredExp>();
    public Dictionary<int, RequiredExp> expsDict;

    // 적 캐릭터 처치 시 획득하는 exp 및 drop item 정보를 drops에 배열로 저장
    public List<DropInfo> drops = new List<DropInfo>();
    public Dictionary<(int, int), DropInfo> dropsDict;

    // 성당에서의 씬무브 정보
    public List<ChapelInfo> chapelInfos = new List<ChapelInfo>();

    // 씬 이동 시 플레이어 생성 좌표 정보
    public List<SceneMoveInfo> sceneMoves = new List<SceneMoveInfo>();
    public Dictionary<(int, int), SceneMoveInfo> sceneMovesDict;

    // 밤의 에너미들의 프리팹 이름 및 소환 관련 정보
    public List<NightSpawn> nightSpawns = new List<NightSpawn>();

    // 캐릭터 정보 (이름, 프리팹 및 얼굴 표정 썸네일 스프라이트 경로)
    public List<CharacterInfo> characterInfos = new List<CharacterInfo>();
    public Dictionary<int, CharacterInfo> characterInfosDict;

    // 마법 목록을 magics에 배열로 저장
    public List<Magic> magics = new List<Magic>();
    public Dictionary<(int, int), Magic> magicsDict;

    // 바이블 추가 능력(Lv.5 / Lv.10) 목록 및 사전
    public List<BibleAbilityDefinition> bibleAbilities = new List<BibleAbilityDefinition>();
    public Dictionary<(int, int), BibleAbilityDefinition> bibleAbilitiesDict =
        new Dictionary<(int, int), BibleAbilityDefinition>();
    private readonly List<BibleAbilityDiagnostic> lastBibleAbilityDiagnostics = new List<BibleAbilityDiagnostic>();
    private readonly HashSet<string> loggedBibleAbilityDiagnostics = new HashSet<string>(System.StringComparer.Ordinal);
    private string lastBibleAbilitySourceName = BibleAbilityLoader.DefaultSourceName;
    public IReadOnlyList<BibleAbilityDiagnostic> LastBibleAbilityDiagnostics => lastBibleAbilityDiagnostics;

    // 무기 목록을 weapons에 배열로 저장
    public List<Weapon> weapons = new List<Weapon>();
    public Dictionary<(int, int), Weapon> weaponDict;

    // 텍스트 스트링을 strings에 배열로 저장 (NarrationController, InputGlyphLabel/Text 등 기존 직접 접근 호환용)
    public List<StringText> strings = new List<StringText>();

    // 대사창에 들어갈 대사를 dialogs에 배열로 저장 (DialogUI 직접 접근 호환용)
    public List<DialogText> dialogs = new List<DialogText>();

    // 게임 컨피그
    public List<Config> configs = new List<Config>();

    // 로컬라이제이션 O(1) 조회 인덱스 및 EN 폴백 캐시
    private Dictionary<EStringType, StringText> stringByEnum = new Dictionary<EStringType, StringText>();
    private Dictionary<int, StringText> stringById = new Dictionary<int, StringText>();
    private Dictionary<int, DialogText> dialogById = new Dictionary<int, DialogText>();
    private Dictionary<EStringType, string> enFallbackStringByEnum = new Dictionary<EStringType, string>();
    private Dictionary<int, string> enFallbackStringById = new Dictionary<int, string>();
    private Dictionary<int, string> enFallbackDialogById = new Dictionary<int, string>();
    private readonly HashSet<string> loggedMissingKeys = new HashSet<string>(System.StringComparer.Ordinal);
    public LanguageDefinition CurrentLanguageDefinition { get; private set; }
    // 인트로 캐릭터id
    public int introCharacterId;
    // 초기 캐릭터id
    public int startCharacterId;
    // 초기 SP 리젠값
    public float initSPRegenInterval;
    // intro 맵의 시작 지점
    [System.NonSerialized]
    public Vector2 introPos = new Vector2(-38f,3.1f);
    // Intro 종료 후 첫 시작 지점
    [System.NonSerialized]
    public Vector2 startPos = new Vector2(-98f, -8.1f);
    // 게임을 로드했을때 chapel의 시작 지점 (세이브가 chapel밖에 안되므로 항상 동일)
    [System.NonSerialized]
    public Vector2 loadPos = new Vector2(-4f, 3.1f);
    // chapel 내의 시설인 여관의 좌표
    [System.NonSerialized]
    public Vector2 innPos = new Vector2(9f, 3.1f);
    // chapel 내의 시설인 연구소의 좌표
    [System.NonSerialized]
    public Vector2 labsPos = new Vector2(-9f, 3.1f);
    // chapel 내의 시설인 무기강화의 좌표
    [System.NonSerialized]
    public Vector2 smithPos = new Vector2(-14f, 3.1f);
    // chapel 내의 레베카 앞 복귀 좌표
    [System.NonSerialized]
    public Vector2 rebeccaPos = new Vector2(0f, 3.1f);

    // resource폴더 내의 item sprite를 배열로 저장
    public string itemSpritePath;
    public Sprite[] itemSprites;
    // resource폴더 내의 face sprite를 배열로 저장
    public string faceSpritePath;
    public Sprite[] faceSprites;

    private string m_Path;
    private string config_Path;
    private bool fileExists;
    public int currentLanguage;
    public static event System.Action<int> OnLanguageChanged;

    private void Awake()
    {
        LocalizationManager.EnsureInitialized();
        m_Path = Application.persistentDataPath;
        config_Path = m_Path + "/option.json";
        fileExists = File.Exists(config_Path);
        if (fileExists)
        {
            ApplyGameConfig();
        }
        else
        {
            Option option = new Option();
            option.language = LocalizationManager.DefaultLanguageId;
            option.bgmVolume = 1.0f;
            option.sfxVolume = 1.0f;
            currentLanguage = option.language;
            Serializer.Save<Option>("option", option);
            StringTextParser(currentLanguage);
        }

        // 모든 캐릭터의 전투 능력치
        TextAsset statsCSV = Resources.Load<TextAsset>("Stats");
        string[] statsData = statsCSV.text.Split(new char[] { '\n' });
        for (int i = 1; i < statsData.Length; i++)
        {
            string[] row = statsData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                Stats _stats = new Stats();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.id);
                int.TryParse(row[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.level);
                int.TryParse(row[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.maxHp);
                int.TryParse(row[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.maxSp);
                int.TryParse(row[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.atk);
                int.TryParse(row[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.def);
                int.TryParse(row[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out _stats.mp);
                stats.Add(_stats);
            }
        }
        statsDict = DataUtils.ToDictionary(stats, s => (s.id, s.level));
        // 플레이어 캐릭터 레벨업 시 필요한 경험치
        TextAsset expCSV = Resources.Load<TextAsset>("RequiedExp");
        string[] expData = expCSV.text.Split(new char[] { '\n' });
        for (int i = 1; i < expData.Length; i++)
        {
            string[] row = expData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                RequiredExp _exps = new RequiredExp();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _exps.level);
                int.TryParse(row[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _exps.requiredExp);
                exps.Add(_exps);
            }
        }
        expsDict = DataUtils.ToDictionary(exps, s => (s.level));
        // 적 캐릭터 처치 시 획득하는 exp와 드롭 아이템
        TextAsset dropCSV = Resources.Load<TextAsset>("Drop");
        string[] dropData = dropCSV.text.Split(new char[] { '\n' });
        for (int i = 1; i < dropData.Length; i++)
        {
            string[] row = dropData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                DropInfo _drop = new DropInfo();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _drop.id);
                int.TryParse(row[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _drop.level);
                int.TryParse(row[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out _drop.dropMin);
                int.TryParse(row[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _drop.dropMax);
                drops.Add(_drop);
            }
        }
        dropsDict = DataUtils.ToDictionary(drops, s => (s.id, s.level));
        // 캐릭터 정보 (이름, 표정 스프라이트, 프리팹 경로 등등)
        TextAsset characterInfoCSV = Resources.Load<TextAsset>("CharacterInfo");
        string[] characterInfoData = characterInfoCSV.text.Split(new char[] { '\n' });
        for (int i = 1; i < characterInfoData.Length; i++)
        {
            string[] row = characterInfoData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                CharacterInfo _info = new CharacterInfo();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _info.id);
                _info.characterName = row[1];
                _info.prefabPath = row[2];
                _info.normalSprite = row[3];
                _info.pleasureSprite = row[4];
                _info.angerSprite = row[5];
                _info.sadSprite = row[6];
                _info.surpriseSprite = row[7];

                characterInfos.Add(_info);
            }
        }
        characterInfosDict = DataUtils.ToDictionary(characterInfos, s => (s.id));
        // 모든 아이템 정보
        TextAsset itemCSV = Resources.Load<TextAsset>("Item");
        string[] ItemData = itemCSV.text.Split(new char[] { '\n' });
        for (int i = 1; i < ItemData.Length; i++)
        {
            string[] row = ItemData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                Item _item = new Item();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemId);
                _item.itemType = row[1].ToEnum<EItemType>();
                _item.itemSubType = row[2].ToEnum<EItemSubType>();
                _item.itemName = row[3].ToEnum<EStringType>();
                _item.itemDesc = row[4].ToEnum<EStringType>();
                int.TryParse(row[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemAtk);
                int.TryParse(row[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemDef);
                int.TryParse(row[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemMp);
                int.TryParse(row[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemMaxHp);
                int.TryParse(row[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemMaxSp);
                int.TryParse(row[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.stamina);
                int.TryParse(row[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.hpRecovery);
                int.TryParse(row[12], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.spRecovery);
                int.TryParse(row[13], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.soul);
                _item.itemSprite = row[14];
                int.TryParse(row[15], NumberStyles.Integer, CultureInfo.InvariantCulture, out _item.itemDefault);
                items.Add(_item);
            }
        }
        itemDict = DataUtils.ToDictionary(items, s => (s.itemId));

        // 마법(바이블) 정보
        TextAsset magicCsv = Resources.Load<TextAsset>("Magic");
        string[] magicData = magicCsv.text.Split(new char[] { '\n' });
        for (int i = 1; i < magicData.Length; i++)
        {
            string[] row = magicData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                Magic _magic = new Magic();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _magic.magicId);
                _magic.magicName = row[1];
                _magic.magicType = row[2].ToEnum<EMagicType>();
                int.TryParse(row[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _magic.level);
                int.TryParse(row[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out _magic.cost);

                // [수정] float 파싱에 CultureInfo.InvariantCulture 적용
                float.TryParse(row[5], NumberStyles.Float, CultureInfo.InvariantCulture, out _magic.damageRatio);
                float.TryParse(row[6], NumberStyles.Float, CultureInfo.InvariantCulture, out _magic.atkRatio);
                float.TryParse(row[7], NumberStyles.Float, CultureInfo.InvariantCulture, out _magic.defRatio);

                int.TryParse(row[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out _magic.hpRecovery);
                int.TryParse(row[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out _magic.spRecovery);

                // [수정]
                float.TryParse(row[10], NumberStyles.Float, CultureInfo.InvariantCulture, out _magic.duration);
                float.TryParse(row[11], NumberStyles.Float, CultureInfo.InvariantCulture, out _magic.tick);

                magics.Add(_magic);
            }
        }
        magicsDict = DataUtils.ToDictionary(magics, s => (s.magicId, s.level));
        LoadBibleAbilitiesFromResources();

        // 무기 정보
        TextAsset weaponCsv = Resources.Load<TextAsset>("Weapon");
        string[] weaponData = weaponCsv.text.Split(new char[] { '\n' });
        for (int i = 1; i < weaponData.Length; i++)
        {
            string[] row = weaponData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                Weapon _weapon = new Weapon();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _weapon.weaponID);
                _weapon.weaponName = row[1];
                _weapon.weaponType = row[2].ToEnum<EWeaponType>();
                int.TryParse(row[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _weapon.level);
                int.TryParse(row[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out _weapon.atkValue);
                int.TryParse(row[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out _weapon.defValue);
                weapons.Add(_weapon);
            }
        }
        weaponDict = DataUtils.ToDictionary(weapons, s => (s.weaponID, s.level));

        // chapel 씬 무브 정보 (empty chapel을 정화했을때 chapel의 sceneMove값이 어떻게 변하는지)
        TextAsset chapelCsv = Resources.Load<TextAsset>("ChapelInfo");
        string[] chapelData = chapelCsv.text.Split(new char[] { '\n' });
        for (int i = 1; i < chapelData.Length; i++)
        {
            string[] row = chapelData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                ChapelInfo _chapel = new ChapelInfo();
                _chapel.emptyChapelName = row[0];
                int.TryParse(row[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _chapel.sceneMoveId);
                _chapel.moveToSceneName = row[2];
                int.TryParse(row[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _chapel.newMoveId);

                chapelInfos.Add(_chapel);
            }
        }

        TextAsset sceneMoveCsv = Resources.Load<TextAsset>("SceneMoveInfo");
        string[] sceneMoveData = sceneMoveCsv.text.Split(new char[] { '\n' });
        for (int i = 1; i < sceneMoveData.Length; i++)
        {
            string[] row = sceneMoveData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                SceneMoveInfo _sceneMove = new SceneMoveInfo();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _sceneMove.sceneMoveId);
                int.TryParse(row[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _sceneMove.startPosId);
                float.TryParse(row[2], NumberStyles.Float, CultureInfo.InvariantCulture, out _sceneMove.positionX);
                float.TryParse(row[3], NumberStyles.Float, CultureInfo.InvariantCulture, out _sceneMove.positionY);
                sceneMoves.Add(_sceneMove);
            }
        }
        sceneMovesDict = DataUtils.ToDictionary(sceneMoves, s => (s.sceneMoveId, s.startPosId));

        TextAsset nightSpawnCsv = Resources.Load<TextAsset>("NightInfo");
        string[] nightSpawnData = nightSpawnCsv.text.Split(new char[] { '\n' });
        for (int i = 1; i < nightSpawnData.Length; i++)
        {
            string[] row = nightSpawnData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                NightSpawn _nightInfo = new NightSpawn();
                int.TryParse(row[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _nightInfo.nightSpawnType);
                int.TryParse(row[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _nightInfo.untilDays);
                _nightInfo.nightKingName = row[2];
                _nightInfo.nightBabyName = row[3];
                int.TryParse(row[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out _nightInfo.spawnRateMin);
                int.TryParse(row[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out _nightInfo.spawnRateMax);
                float.TryParse(row[6], NumberStyles.Float, CultureInfo.InvariantCulture, out _nightInfo.spawnRandomPosX);
                float.TryParse(row[7], NumberStyles.Float, CultureInfo.InvariantCulture, out _nightInfo.spawnRandomPosY);
                nightSpawns.Add(_nightInfo);
            }
        }

        // 게임 컨피그
        TextAsset configCSV = Resources.Load<TextAsset>("Config");
        string[] configData = configCSV.text.Split(new char[] { '\n' });
        for (int i = 1; i < configData.Length; i++)
        {
            string[] row = configData[i].Split(new char[] { ',' });
            if (row[0] != "")
            {
                Config _config = new Config();
                _config.key = row[0].ToEnum<Ekey>();
                _config.value = row[1];
                configs.Add(_config);
            }
        }
        // 컨피그의 enum형 key값에 따라 처리해주는 내용
        Config[] configArray = configs.ToArray();
        for (int i = 0; i < configArray.Length; i++)
        {
            if (configArray[i].key == Ekey.INTRO_CHARACTER)
            {
                introCharacterId = int.Parse(configArray[i].value, CultureInfo.InvariantCulture);
            }
            if (configArray[i].key == Ekey.START_CHARACTER)
            {
                startCharacterId = int.Parse(configArray[i].value, CultureInfo.InvariantCulture);
            }
            if (configArray[i].key == Ekey.DEFAULT_SP_REGENE)
            {
                initSPRegenInterval = float.Parse(configArray[i].value, CultureInfo.InvariantCulture);
            }
            if (configArray[i].key == Ekey.PATH_ITEM_SPRITE)
            {
                itemSpritePath = configArray[i].value;
                itemSprites = Resources.LoadAll<Sprite>(itemSpritePath.Trim());
                // Some configurations specify the original sheet instead of the whole folder.
                var mergedIcons = new System.Collections.Generic.List<Sprite>(itemSprites);
                foreach (var icon in Resources.LoadAll<Sprite>("Images/Item/item_bible_extra"))
                    if (!mergedIcons.Exists(existing => existing && existing.name == icon.name)) mergedIcons.Add(icon);
                itemSprites = mergedIcons.ToArray();
            }
            if (configArray[i].key == Ekey.PATH_FACE_SPRITE)
            {
                faceSpritePath = configArray[i].value;
                faceSprites = Resources.LoadAll<Sprite>(faceSpritePath.Trim());
            }
        }
    }
    public void StringTextParser(int _language)
    {
        TrySetLanguage(_language);
    }

    public bool TrySetLanguage(int _language)
    {
        return LocalizationManager.TryChangeLanguage(this, _language);
    }

    public void ApplyLocalizationSnapshot(LocalizationTableSnapshot snapshot)
    {
        if (snapshot == null)
        {
            return;
        }

        if (strings == null)
        {
            strings = new List<StringText>();
        }
        strings.Clear();
        if (snapshot.Strings != null)
        {
            strings.AddRange(snapshot.Strings);
        }

        if (dialogs == null)
        {
            dialogs = new List<DialogText>();
        }
        dialogs.Clear();
        if (snapshot.Dialogs != null)
        {
            dialogs.AddRange(snapshot.Dialogs);
        }

        stringByEnum = snapshot.StringByEnum ?? new Dictionary<EStringType, StringText>();
        stringById = snapshot.StringById ?? new Dictionary<int, StringText>();
        dialogById = snapshot.DialogById ?? new Dictionary<int, DialogText>();
        enFallbackStringByEnum = snapshot.FallbackStringByEnum ?? new Dictionary<EStringType, string>();
        enFallbackStringById = snapshot.FallbackStringById ?? new Dictionary<int, string>();
        enFallbackDialogById = snapshot.FallbackDialogById ?? new Dictionary<int, string>();

        CurrentLanguageDefinition = snapshot.Language;
        currentLanguage = snapshot.Language != null
            ? snapshot.Language.ID
            : LocalizationManager.DefaultLanguageId;

        // 4단계: 등록된 모든 LocalizedFont에 새 폰트·머티리얼을 OnLanguageChanged 발행보다 먼저 적용
        if (snapshot.FontAsset != null && snapshot.Language != null)
        {
            FontManager.ApplyLoadedFont(snapshot.Language.FontKey, snapshot.FontAsset);
        }

        // 5단계: 데이터 및 폰트 교체가 모두 완료된 뒤 UI 텍스트·레이아웃 갱신 이벤트 발행
        ValidateBibleAbilityDescriptionsAfterLocalization();
        OnLanguageChanged?.Invoke(currentLanguage);
    }

    public BibleAbilityLoadResult LoadBibleAbilitiesFromResources(BibleAbilityRuleCatalog ruleCatalog = null)
    {
        lastBibleAbilitySourceName = BibleAbilityLoader.DefaultSourceName;
        BibleAbilityLoadResult result = BibleAbilityLoader.LoadFromResources(itemDict, magicsDict, ruleCatalog);
        ApplyBibleAbilityLoadResult(result);
        return result;
    }

    public BibleAbilityLoadResult ReloadBibleAbilitiesFromCsv(
        string csvText,
        string sourceName = BibleAbilityLoader.DefaultSourceName,
        BibleAbilityRuleCatalog ruleCatalog = null)
    {
        lastBibleAbilitySourceName = string.IsNullOrWhiteSpace(sourceName)
            ? BibleAbilityLoader.DefaultSourceName
            : sourceName;
        BibleAbilityLoadResult result = BibleAbilityLoader.Parse(csvText, lastBibleAbilitySourceName, itemDict, magicsDict, ruleCatalog);
        ApplyBibleAbilityLoadResult(result);
        return result;
    }

    public bool TryGetBibleAbility(int magicId, int unlockLevel, out BibleAbilityDefinition definition)
    {
        if (bibleAbilitiesDict != null && bibleAbilitiesDict.TryGetValue((magicId, unlockLevel), out definition))
        {
            return true;
        }

        definition = null;
        return false;
    }

    private void ApplyBibleAbilityLoadResult(BibleAbilityLoadResult result)
    {
        var nextDict = new Dictionary<(int, int), BibleAbilityDefinition>();
        var nextList = new List<BibleAbilityDefinition>();

        if (result != null && result.Abilities != null)
        {
            foreach (KeyValuePair<(int magicId, int unlockLevel), BibleAbilityDefinition> kv in result.Abilities)
            {
                nextDict.Add(kv.Key, kv.Value);
                nextList.Add(kv.Value);
            }
        }

        // 임시 사전에 검증된 결과로 원자적 교체 (이전 행이 남지 않도록 보장)
        bibleAbilitiesDict = nextDict;
        bibleAbilities = nextList;

        lastBibleAbilityDiagnostics.Clear();
        if (result != null && result.Diagnostics != null)
        {
            for (int i = 0; i < result.Diagnostics.Count; i++)
            {
                BibleAbilityDiagnostic diagnostic = result.Diagnostics[i];
                lastBibleAbilityDiagnostics.Add(diagnostic);

                if (result.HasFileOrHeaderError)
                {
                    string dedupKey = $"BibleAbilityHeader:{diagnostic.Code}:{diagnostic.FileName}:{diagnostic.Reason}";
                    if (loggedBibleAbilityDiagnostics.Add(dedupKey))
                    {
                        Debug.LogError(diagnostic.FormatMessage());
                    }
                }
                else if (diagnostic.Severity == BibleAbilityDiagnosticSeverity.Error)
                {
                    Debug.LogError(diagnostic.FormatMessage());
                }
                else
                {
                    Debug.LogWarning(diagnostic.FormatMessage());
                }
            }
        }

        ValidateBibleAbilityDescriptionsAfterLocalization();
    }

    public IReadOnlyList<BibleAbilityDiagnostic> ValidateBibleAbilityDescriptionsAfterLocalization()
    {
        if (bibleAbilitiesDict == null || bibleAbilitiesDict.Count == 0)
        {
            return System.Array.Empty<BibleAbilityDiagnostic>();
        }

        List<BibleAbilityDiagnostic> diagnostics = BibleAbilityLoader.ValidateLoadedDescriptions(
            bibleAbilitiesDict,
            HasLocalizedStringForKey,
            lastBibleAbilitySourceName);

        for (int i = 0; i < diagnostics.Count; i++)
        {
            BibleAbilityDiagnostic diagnostic = diagnostics[i];
            string dedupKey = $"BibleAbilityDesc:{currentLanguage}:{diagnostic.MagicId}:{diagnostic.UnlockLevel}:{diagnostic.Reason}";
            if (loggedBibleAbilityDiagnostics.Add(dedupKey))
            {
                Debug.LogWarning(diagnostic.FormatMessage());
            }
        }

        return diagnostics;
    }

    private bool HasLocalizedStringForKey(string descriptionKey)
    {
        if (string.IsNullOrWhiteSpace(descriptionKey))
        {
            return false;
        }

        if (!System.Enum.TryParse<EStringType>(descriptionKey, false, out EStringType enumValue) ||
            !System.Enum.IsDefined(typeof(EStringType), enumValue))
        {
            return false;
        }

        if (stringByEnum != null &&
            stringByEnum.TryGetValue(enumValue, out StringText entry) &&
            entry != null &&
            !string.IsNullOrWhiteSpace(entry.stringText))
        {
            return true;
        }

        if (enFallbackStringByEnum != null &&
            enFallbackStringByEnum.TryGetValue(enumValue, out string enText) &&
            !string.IsNullOrWhiteSpace(enText))
        {
            return true;
        }

        return false;
    }

    public void SaveGameConfig(int _language, float _bgmVolume, float _sfxVolume)
    {
        Option option = Serializer.Load<Option>("option");
        if (option == null)
            option = new Option();

        option.language = _language;
        option.bgmVolume = _bgmVolume;
        option.sfxVolume = _sfxVolume;

        // bindingsJson은 기존 값 유지
        Serializer.Save<Option>("option", option);
    }

    public void ApplyGameConfig()
    {
        Option option = Serializer.Load<Option>("option");
        if (option == null)
        {
            option = new Option
            {
                language = LocalizationManager.DefaultLanguageId,
                bgmVolume = 1.0f,
                sfxVolume = 1.0f
            };
        }

        int resolvedLanguage = LocalizationManager.ResolveEffectiveLanguageId(option.language);
        currentLanguage = resolvedLanguage;
        // 볼륨 설정 적용
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetVolume(SoundType.BGM, option.bgmVolume);
            SoundManager.Instance.SetVolume(SoundType.SFX, option.sfxVolume);
        }
        StringTextParser(currentLanguage);
    }
    // 스트링을 스프라이트 파일명으로 변환
    public Sprite GetSprite(string _name, Sprite[] _sprites)
    {
        for (int i = 0; i < _sprites.Length; i++)
        {
            if (_name.Trim().Equals(_sprites[i].name))
            {
                return _sprites[i];
            }
        }
        return null;
    }

    // Enum으로 스트링 찾기 (EN 폴백, 미정의·누락 키는 키 문자열 반환 + 최초 1회만 경고)
    public string FindStringByEnum(string enumTxt)
    {
        if (string.IsNullOrWhiteSpace(enumTxt))
        {
            LogMissingKeyOnce("StringEnum:<empty>", "[Parser] FindStringByEnum에 빈 키가 전달되었습니다.");
            return enumTxt ?? string.Empty;
        }

        if (System.Enum.TryParse<EStringType>(enumTxt, false, out EStringType enumValue) &&
            System.Enum.IsDefined(typeof(EStringType), enumValue))
        {
            return ResolveStringByEnumInternal(enumValue, enumTxt);
        }

        LogMissingKeyOnce(
            "StringEnum:" + enumTxt,
            $"[Parser] EStringType에 정의되지 않은 UI 키가 조회되었습니다: '{enumTxt}'");
        return enumTxt;
    }

    public string FindStringByEnum(EStringType enumValue)
    {
        return ResolveStringByEnumInternal(enumValue, enumValue.ToString());
    }

    public bool TryGetStringById(int stringId, out StringText entry)
    {
        if (stringById != null && stringById.TryGetValue(stringId, out entry) && entry != null)
        {
            return true;
        }

        entry = null;
        return false;
    }

    public string GetStringById(int stringId)
    {
        if (stringById != null &&
            stringById.TryGetValue(stringId, out StringText entry) &&
            entry != null &&
            !string.IsNullOrWhiteSpace(entry.stringText))
        {
            return entry.stringText;
        }

        if (enFallbackStringById != null &&
            enFallbackStringById.TryGetValue(stringId, out string enText) &&
            !string.IsNullOrWhiteSpace(enText))
        {
            return enText;
        }

        string idKey = stringId.ToString(CultureInfo.InvariantCulture);
        LogMissingKeyOnce(
            "StringId:" + idKey,
            $"[Parser] StringText ID '{idKey}'를 현재 언어 및 EN 폴백에서 찾을 수 없습니다.");
        return idKey;
    }

    public bool TryGetDialogById(int dialogId, out DialogText entry)
    {
        if (dialogById != null && dialogById.TryGetValue(dialogId, out entry) && entry != null)
        {
            return true;
        }

        entry = null;
        return false;
    }

    public string GetDialogTextById(int dialogId)
    {
        if (dialogById != null &&
            dialogById.TryGetValue(dialogId, out DialogText entry) &&
            entry != null &&
            !string.IsNullOrWhiteSpace(entry.dialogTextEN))
        {
            return entry.dialogTextEN;
        }

        if (enFallbackDialogById != null &&
            enFallbackDialogById.TryGetValue(dialogId, out string enText) &&
            !string.IsNullOrWhiteSpace(enText))
        {
            return enText;
        }

        string idKey = dialogId.ToString(CultureInfo.InvariantCulture);
        LogMissingKeyOnce(
            "DialogId:" + idKey,
            $"[Parser] DialogText ID '{idKey}'를 현재 언어 및 EN 폴백에서 찾을 수 없습니다.");
        return idKey;
    }

    private string ResolveStringByEnumInternal(EStringType enumValue, string keyLabel)
    {
        if (stringByEnum != null &&
            stringByEnum.TryGetValue(enumValue, out StringText entry) &&
            entry != null &&
            !string.IsNullOrWhiteSpace(entry.stringText))
        {
            return entry.stringText;
        }

        if (enFallbackStringByEnum != null &&
            enFallbackStringByEnum.TryGetValue(enumValue, out string enText) &&
            !string.IsNullOrWhiteSpace(enText))
        {
            return enText;
        }

        LogMissingKeyOnce(
            "StringEnum:" + keyLabel,
            $"[Parser] StringText 키 '{keyLabel}'를 현재 언어 및 EN 폴백에서 찾을 수 없습니다.");
        return keyLabel;
    }

    private void LogMissingKeyOnce(string deduplicationKey, string message)
    {
        if (loggedMissingKeys.Add(deduplicationKey))
        {
            Debug.LogWarning(message);
        }
    }
    public bool TryGetItemById(int id, out Item item)
    {
        if (itemDict != null && itemDict.TryGetValue(id, out var found))
        {
            item = found;
            return true;
        }

        item = null;   // 실패 경로에서 반드시 대입
        return false;
    }
}

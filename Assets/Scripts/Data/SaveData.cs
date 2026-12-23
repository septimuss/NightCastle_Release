using System.Collections.Generic;

[System.Serializable]
public struct BodyItemData
{
    public int itemId;
    public int count;

    public BodyItemData(int id, int cnt)
    {
        itemId = id;
        count = cnt;
    }
}

[System.Serializable]
public struct WallData
{
    public int wallId;
    public bool isDestroyed;

    public WallData(int id, bool destroyed)
    {
        wallId = id;
        isDestroyed = destroyed;
    }
}
[System.Serializable]
public struct BossData
{
    public string bossId;
    public bool isDefeated;

    public BossData(string id, bool defeated)
    {
        bossId = id;
        isDefeated = defeated;
    }
}
[System.Serializable]
public class WaveClearData
{
    public string sceneName;
    public bool isCleared;
    public WaveClearData(string sceneName, bool isCleared)
    {
        this.sceneName = sceneName;
        this.isCleared = isCleared;
    }
}

[System.Serializable]
public struct ShopData
{
    public string shopId;
    public bool isOpened;

    public ShopData(string id, bool opened)
    {
        shopId = id;
        isOpened = opened;
    }
}

[System.Serializable]
public struct BibleLevelData
{
    public int bibleId;
    public int currentLevel;

    public BibleLevelData(int id, int level)
    {
        bibleId = id;
        currentLevel = level;
    }
}
[System.Serializable]
public struct WeaponLevelData
{
    public int weaponId;
    public int currentLevel;

    public WeaponLevelData(int id, int level)
    {
        weaponId = id;
        currentLevel = level;
    }
}
[System.Serializable]
public struct TriggerMoverData
{
    public int triggerId;
    public bool isActivated;

    public TriggerMoverData(int id, bool activated)
    {
        triggerId = id;
        isActivated = activated;
    }
}
[System.Serializable]
public class SaveData
{
    public int saveDifficulty; // Missing in older saves: Normal = 0.
    public int saveCharacterId;
    public int saveCurrentLevel;
    public int saveCurrentSoul;
    public List<Item> saveInventoryItems;
    public Item saveEquipedWeapon;
    public Item saveSubWeapon; // Missing in older saves: null (미장착)
    public Item[] saveEquipedBible;
    public Magic[] saveCurrentMagic;
    public CurrentTime saveCurrentTime;
    public int saveCurrentHour;
    public int saveCurrentMin;
    public string saveChapelSceneName;
    public bool saveIntroClear;
    public List<Interaction> saveInteractions;
    public List<WallData> saveDestroyedWalls;
    public bool saveHasReviveToday;
    public int saveLastReviveDay;
    public int saveMaxStaminaPoints;
    public int saveCurrentStaminaGauge;
    public bool saveTransmissionActive;
    public bool saveNightBossMeet;
    public List<BodyItemData> saveBodyItemCounts;
    public List<int> saveConsumedBodyItems; // 신규: 현재 소모되어 비활성 상태인 바디아이템 ID 목록 (없으면 전부 스폰)
    public List<BossData> saveDefeatedBosses;
    public List<WaveClearData> saveClearedWaves;
    public List<ShopData> saveOpenedShops;
    public List<BibleLevelData> saveBibleLevels; // Bible Level 정보
    public List<WeaponLevelData> saveWeaponLevels; // Weapon Level 정보
    public List<TriggerMoverData> saveTriggeredMovers;
    public List<string> saveShownTutorialIds;
}

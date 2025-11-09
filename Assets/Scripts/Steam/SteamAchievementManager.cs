using UnityEngine;
using System;

#if STEAMWORKS
using Steamworks;
#endif

public class SteamAchievementManager : MonoBehaviour
{
    public static SteamAchievementManager I { get; private set; }

    [Header("설정(총 갯수/임계치)")]
    public SteamAchievementConfig config;

#if STEAMWORKS
    bool _inited;
    private Callback<UserStatsStored_t> _cbStatsStored;
    private Callback<UserAchievementStored_t> _cbAchStored;
#endif

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this; DontDestroyOnLoad(gameObject);

#if STEAMWORKS
        try
        {
            _inited = SteamAPI.Init();
            if (!_inited) Debug.LogWarning("[Steam] SteamAPI.Init failed.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[Steam] Init Exception: {e}");
            _inited = false;
        }

        if (_inited)
        {
            _cbStatsStored = Callback<UserStatsStored_t>.Create(
                p => Debug.Log($"[Steam] StatsStored: {p.m_eResult}"));
            _cbAchStored = Callback<UserAchievementStored_t>.Create(
                p => Debug.Log($"[Steam] AchievementStored: {p.m_rgchAchievementName}"));
        }
#else
        // Non-Steam 빌드: 아무 것도 하지 않음(노이슈)
        Debug.Log("[Achievements] Running in NO-STEAM mode (noop).");
#endif
    }

    void Update()
    {
#if STEAMWORKS
        if (_inited) SteamAPI.RunCallbacks();
#endif
    }

    void OnDestroy()
    {
#if STEAMWORKS
        if (_inited) SteamAPI.Shutdown();
#endif
    }

    // --------- 내부 헬퍼 ---------
    bool Ensure()
    {
#if STEAMWORKS
        if (!_inited) { Debug.LogWarning("[Steam] Not initialized."); return false; }
        if (config == null) { Debug.LogWarning("[Steam] Config is null."); return false; }
        return true;
#else
        // Non-Steam: 항상 false 반환해서 아래 공개 API가 조용히 리턴되게 함
        return false;
#endif
    }

#if STEAMWORKS
    void Store() { SteamUserStats.StoreStats(); }

    bool IsAchieved(string ach)
    {
        bool ok;
        if (!SteamUserStats.GetAchievement(ach, out ok)) return false;
        return ok;
    }

    void Unlock(string ach, bool storeNow = true)
    {
        if (IsAchieved(ach)) return;
        SteamUserStats.SetAchievement(ach);
        if (storeNow) Store();
    }

    int GetIntStat(string stat)
    {
        int v; if (!SteamUserStats.GetStat(stat, out v)) v = 0;
        return v;
    }

    void SetIntStat(string stat, int value, bool storeNow = true)
    {
        SteamUserStats.SetStat(stat, value);
        if (storeNow) Store();
    }
#else
    // Non-Steam용 No-op 헬퍼들 (시그니처 동일)
    void Store() { }
    bool IsAchieved(string ach) => false;
    void Unlock(string ach, bool storeNow = true) { }
    int GetIntStat(string stat) => 0;
    void SetIntStat(string stat, int value, bool storeNow = true) { }
#endif

    // --------- 공개 API (게임 로직에서 그대로 사용) ---------

    public void AddEnemyKill(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.ENEMY_KILL_COUNT) + delta;
        SetIntStat(SteamStatIds.ENEMY_KILL_COUNT, next, storeNow: false);
        if (next >= config.kill100Threshold) Unlock(SteamAchievementIds.KILL_100_ENEMIES, storeNow: false);
        Store();
    }

    public void RegisterBossKill(EStringType boss)
    {
        if (!Ensure()) return;

        switch (boss)
        {
            case EStringType.NAME_SABER:
                SetIntStat(SteamStatIds.BOSS_01_KILL, 1, storeNow: false);
                Unlock(SteamAchievementIds.KILL_BOSS_01, storeNow: false);
                break;
            case EStringType.NAME_ASSASSIN:
                SetIntStat(SteamStatIds.BOSS_02_KILL, 1, storeNow: false);
                Unlock(SteamAchievementIds.KILL_BOSS_02, storeNow: false);
                break;
            case EStringType.NAME_ANGEL:
                SetIntStat(SteamStatIds.BOSS_03_KILL, 1, storeNow: false);
                Unlock(SteamAchievementIds.KILL_BOSS_03, storeNow: false);
                break;
            case EStringType.NAME_ELIGOS:
                SetIntStat(SteamStatIds.BOSS_04_KILL, 1, storeNow: false);
                Unlock(SteamAchievementIds.KILL_BOSS_04, storeNow: false);
                break;
            case EStringType.NAME_LILITH:
                SetIntStat(SteamStatIds.BOSS_05_KILL, 1, storeNow: false);
                Unlock(SteamAchievementIds.KILL_BOSS_05, storeNow: false);
                break;
            case EStringType.NAME_NIGHTKING:
                SetIntStat(SteamStatIds.BOSS_HIDDEN_KILL, 1, storeNow: false);
                Unlock(SteamAchievementIds.KILL_BOSS_HIDDEN, storeNow: false);
                break;
        }
        Store();
    }

    public void AddStone(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.STONE_COUNT) + delta;
        SetIntStat(SteamStatIds.STONE_COUNT, next, storeNow: false);
        if (next >= config.totalStones) Unlock(SteamAchievementIds.GET_STONE, storeNow: false);
        Store();
    }

    public void AddBible(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.BIBLE_COUNT) + delta;
        SetIntStat(SteamStatIds.BIBLE_COUNT, next, storeNow: false);
        if (next >= config.totalBibles) Unlock(SteamAchievementIds.GET_BIBLE, storeNow: false);
        Store();
    }

    public void AddWeapon(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.WEAPON_COUNT) + delta;
        SetIntStat(SteamStatIds.WEAPON_COUNT, next, storeNow: false);
        if (next >= config.totalWeapons) Unlock(SteamAchievementIds.GET_WEAPON, storeNow: false);
        Store();
    }

    public void AddMaxHP(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.MAXHP_COUNT) + delta;
        SetIntStat(SteamStatIds.MAXHP_COUNT, next, storeNow: false);
        if (next >= config.totalMHP) Unlock(SteamAchievementIds.GET_MAXHP, storeNow: false);
        Store();
    }

    public void AddMaxSP(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.MAXSP_COUNT) + delta;
        SetIntStat(SteamStatIds.MAXSP_COUNT, next, storeNow: false);
        if (next >= config.totalMSP) Unlock(SteamAchievementIds.GET_MAXSP, storeNow: false);
        Store();
    }

    public void AddStamina(int delta = 1)
    {
        if (!Ensure()) return;
        int next = GetIntStat(SteamStatIds.STAMINA_COUNT) + delta;
        SetIntStat(SteamStatIds.STAMINA_COUNT, next, storeNow: false);
        if (next >= config.totalStamina) Unlock(SteamAchievementIds.GET_STAMINA, storeNow: false);
        Store();
    }

    public void UpdateLevel(int currentLevel)
    {
        if (!Ensure()) return;
        SetIntStat(SteamStatIds.LEVEL_COUNT, currentLevel, storeNow: false);
        if (currentLevel >= config.level10) Unlock(SteamAchievementIds.LEVEL_10, storeNow: false);
        if (currentLevel >= config.level20) Unlock(SteamAchievementIds.LEVEL_20, storeNow: false);
        if (currentLevel >= config.level30) Unlock(SteamAchievementIds.LEVEL_30, storeNow: false);
        Store();
    }

    public void CompleteGameWithDayCount(int daysUsed)
    {
        if (!Ensure()) return;
        SetIntStat(SteamStatIds.DAY_COUNT, daysUsed, storeNow: false);
        if (daysUsed <= config.dayLimit) Unlock(SteamAchievementIds.DOOMSDAY, storeNow: false);
        Store();
    }

    public void DevResetAll(bool includeAchievements = true)
    {
        if (!Ensure()) return;
#if STEAMWORKS
        SteamUserStats.ResetAllStats(includeAchievements);
        Store();
#endif
    }
}

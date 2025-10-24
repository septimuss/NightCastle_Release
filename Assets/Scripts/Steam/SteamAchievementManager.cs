using UnityEngine;
using Steamworks;
using System;

public class SteamAchievementManager : MonoBehaviour
{
    public static SteamAchievementManager I { get; private set; }

    [Header("설정(총 갯수/임계치)")]
    public SteamAchievementConfig config;

    bool _inited;

    private Callback<UserStatsStored_t> _cbStatsStored;
    private Callback<UserAchievementStored_t> _cbAchStored;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this; DontDestroyOnLoad(gameObject);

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
            _cbStatsStored = Callback<UserStatsStored_t>.Create(p => Debug.Log($"[Steam] StatsStored: {p.m_eResult}"));
            _cbAchStored = Callback<UserAchievementStored_t>.Create(p => Debug.Log($"[Steam] AchievementStored: {p.m_rgchAchievementName}"));
        }
    }

    void Update() { if (_inited) SteamAPI.RunCallbacks(); }
    void OnDestroy() { if (_inited) SteamAPI.Shutdown(); }

    // ---------------- 공용 헬퍼 ----------------

    bool Ensure()
    {
        if (!_inited)
        {
            Debug.LogWarning("[Steam] Not initialized.");
            return false;
        }
        if (config == null)
        {
            Debug.LogWarning("[Steam] Config is null.");
            return false;
        }
        return true;
    }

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

    // ---------------- 연결 API (게임 로직에서 호출) ----------------

    // (1) 일반 적 처치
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

    // (3) 수집형: 획득 시 1씩 증가 (총 갯수와 같거나 크면 업적 해제)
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

    // (4) 레벨 업적: 현재 레벨을 바로 세팅해 주면 임계치 평가
    public void UpdateLevel(int currentLevel)
    {
        if (!Ensure()) return;
        SetIntStat(SteamStatIds.LEVEL_COUNT, currentLevel, storeNow: false);

        if (currentLevel >= config.level10) Unlock(SteamAchievementIds.LEVEL_10, storeNow: false);
        if (currentLevel >= config.level20) Unlock(SteamAchievementIds.LEVEL_20, storeNow: false);
        if (currentLevel >= config.level30) Unlock(SteamAchievementIds.LEVEL_30, storeNow: false);
        Store();
    }

    // (5) 일수 제한 업적: "클리어 시 일수"를 넘겨서 평가
    public void CompleteGameWithDayCount(int daysUsed)
    {
        if (!Ensure()) return;
        SetIntStat(SteamStatIds.DAY_COUNT, daysUsed, storeNow: false);
        if (daysUsed <= config.dayLimit) Unlock(SteamAchievementIds.DOOMSDAY, storeNow: false);
        Store();
    }

    // (개발용) 전체 리셋
    public void DevResetAll(bool includeAchievements = true)
    {
        if (!Ensure()) return;
        SteamUserStats.ResetAllStats(includeAchievements);
        Store();
    }
}

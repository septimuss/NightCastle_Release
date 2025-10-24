// SteamAchievementsDebugger.cs
using UnityEngine;
using Steamworks;
using System;
using System.Collections.Generic;

public class SteamAchievementsDebugger : MonoBehaviour
{
    [Header("선택: 총 갯수/임계치 설정 (없으면 기본값 사용)")]
    public SteamAchievementConfig config; // null이면 내부 기본값으로 대체

    // --- 내부 기본 임계치 (config 없을 때 사용) ---
    [SerializeField] int defaultTotalStones = 12;
    [SerializeField] int defaultTotalBibles = 6;
    [SerializeField] int defaultTotalWeapons = 5;
    [SerializeField] int defaultTotalMaxHP = 10;
    [SerializeField] int defaultTotalMaxSP = 10;
    [SerializeField] int defaultTotalStamina = 3;
    [SerializeField] int defaultKill100 = 100;
    [SerializeField] int defaultLv10 = 10, defaultLv20 = 20, defaultLv30 = 30;
    [SerializeField] int defaultDayLimit = 30;

    // 비교 연산
    enum Op { GE, LE }

    // 업적-스탯 매핑 정의
    [Serializable]
    class Row
    {
        public string displayKo;   // 한국어 표기 (디버거용 표시)
        public string ach;         // Achievement API Name
        public string stat;        // 연결 스탯 (없으면 null/빈 문자열)
        public Op op;              // 임계 비교 (>= / <=)
        public int threshold;      // 임계값
        public bool immediate;     // 즉시형(버튼으로 바로 해제)
        // 런타임 캐시
        public bool achieved;
        public uint unlockTime;
        public int statValue;
    }

    List<Row> rows = new();

    // 스크롤
    Vector2 scroll;
    bool inited;
    string userName = "-";

    void Start()
    {
        TryInitSteam();
        BuildRowsFromTable();
        RefreshAll();
    }

    void Update()
    {
        if (inited) SteamAPI.RunCallbacks();
    }

    void OnDestroy()
    {
        if (inited) SteamAPI.Shutdown();
    }

    void TryInitSteam()
    {
        try { inited = SteamAPI.Init(); }
        catch { inited = false; }
        if (inited) userName = SteamFriends.GetPersonaName();
    }

    int CFG(int v, int fallback) => v > 0 ? v : fallback;

    int TotalStones => config ? CFG(config.totalStones, defaultTotalStones) : defaultTotalStones;
    int TotalBibles => config ? CFG(config.totalBibles, defaultTotalBibles) : defaultTotalBibles;
    int TotalWeapons => config ? CFG(config.totalWeapons, defaultTotalWeapons) : defaultTotalWeapons;
    int TotalMaxHP => config ? CFG(config.totalMHP, defaultTotalMaxHP) : defaultTotalMaxHP;
    int TotalMaxSP => config ? CFG(config.totalMSP, defaultTotalMaxSP) : defaultTotalMaxSP;
    int TotalStamina => config ? CFG(config.totalStamina, defaultTotalStamina) : defaultTotalStamina;
    int K100 => config ? CFG(config.kill100Threshold, defaultKill100) : defaultKill100;
    int LV10 => config ? CFG(config.level10, defaultLv10) : defaultLv10;
    int LV20 => config ? CFG(config.level20, defaultLv20) : defaultLv20;
    int LV30 => config ? CFG(config.level30, defaultLv30) : defaultLv30;
    int DayLimit => config ? CFG(config.dayLimit, defaultDayLimit) : defaultDayLimit;

    void BuildRowsFromTable()
    {
        rows.Clear();

        // ====== 표 기반 매핑 ======
        // 이름 | 조건 | ach | Stats

        // 배틀마스터 — 적 100마리 처치 (>= 100)
        rows.Add(new Row { displayKo = "100년이르다!", ach = "KILL_100_ENEMIES", stat = "ENEMY_KILL_COUNT", op = Op.GE, threshold = K100 });

        // 보스류 — 일회성 달성 (스탯은 1로 세팅, 즉시형으로도 해제 버튼 제공)
        rows.Add(new Row { displayKo = "타락한 야심가(붉은 기사)", ach = "KILL_BOSS_01", stat = "BOSS_01_KILL", op = Op.GE, threshold = 1, immediate = true });
        rows.Add(new Row { displayKo = "자유의 절규(어새신)", ach = "KILL_BOSS_02", stat = "BOSS_02_KILL", op = Op.GE, threshold = 1, immediate = true });
        rows.Add(new Row { displayKo = "평등한 죽음(말코시어스)", ach = "KILL_BOSS_03", stat = "BOSS_03_KILL", op = Op.GE, threshold = 1, immediate = true });
        rows.Add(new Row { displayKo = "실추된 이상(엘리고스)", ach = "KILL_BOSS_04", stat = "BOSS_04_KILL", op = Op.GE, threshold = 1, immediate = true });
        rows.Add(new Row { displayKo = "꿈의 끝(최종보스)", ach = "KILL_BOSS_05", stat = "BOSS_05_KILL", op = Op.GE, threshold = 1, immediate = true });
        rows.Add(new Row { displayKo = "헛된 희망(황금의 왕)", ach = "KILL_BOSS_HIDDEN", stat = "BOSS_HIDDEN_KILL", op = Op.GE, threshold = 1, immediate = true });

        // 수집류 — 전부 획득(>= 총 갯수)
        rows.Add(new Row { displayKo = "조디악콜렉터(성좌석 전부)", ach = "GET_STONE", stat = "STONE_COUNT", op = Op.GE, threshold = TotalStones });
        rows.Add(new Row { displayKo = "바이블콜렉터(전부)", ach = "GET_BIBLE", stat = "BIBLE_COUNT", op = Op.GE, threshold = TotalBibles });
        rows.Add(new Row { displayKo = "웨폰콜렉터(전부)", ach = "GET_WEAPON", stat = "WEAPON_COUNT", op = Op.GE, threshold = TotalWeapons });
        rows.Add(new Row { displayKo = "완벽한육체(전부)", ach = "GET_MAXHP", stat = "MAXHP_COUNT", op = Op.GE, threshold = TotalMaxHP });
        rows.Add(new Row { displayKo = "완벽한정신(전부)", ach = "GET_MAXSP", stat = "MAXSP_COUNT", op = Op.GE, threshold = TotalMaxSP });
        rows.Add(new Row { displayKo = "3배빠르다!", ach = "GET_STAMINA", stat = "STAMINA_COUNT", op = Op.GE, threshold = TotalStamina });

        // 레벨 — 현재 레벨이 임계 이상
        rows.Add(new Row { displayKo = "초급성기사(Lv10)", ach = "LEVEL_10", stat = "LEVEL_COUNT", op = Op.GE, threshold = LV10 });
        rows.Add(new Row { displayKo = "숙련성기사(Lv20)", ach = "LEVEL_20", stat = "LEVEL_COUNT", op = Op.GE, threshold = LV20 });
        rows.Add(new Row { displayKo = "정예성기사(Lv30)", ach = "LEVEL_30", stat = "LEVEL_COUNT", op = Op.GE, threshold = LV30 });

        // 일수 제한 — <= 30
        rows.Add(new Row { displayKo = "마지막 날", ach = "DOOMSDAY", stat = "DAY_COUNT", op = Op.LE, threshold = DayLimit });
    }

    void RefreshAll()
    {
        if (!inited) return;

        foreach (var r in rows)
        {
            // 업적 상태
            SteamUserStats.GetAchievementAndUnlockTime(r.ach, out r.achieved, out r.unlockTime);

            // 스탯 상태
            r.statValue = 0;
            if (!string.IsNullOrEmpty(r.stat))
            {
                // 정수 스탯만 가정(표 기반)
                int v; if (SteamUserStats.GetStat(r.stat, out v)) r.statValue = v;
            }
        }
    }

    void Store() => SteamUserStats.StoreStats();

    void SetStat(string stat, int value, bool storeNow = true)
    {
        SteamUserStats.SetStat(stat, value);
        if (storeNow) Store();
    }

    void AddStat(string stat, int delta, bool storeNow = true)
    {
        int v = 0; SteamUserStats.GetStat(stat, out v);
        SetStat(stat, v + delta, storeNow);
    }

    void Unlock(string ach, bool storeNow = true)
    {
        bool ok; SteamUserStats.GetAchievement(ach, out ok);
        if (!ok) SteamUserStats.SetAchievement(ach);
        if (storeNow) Store();
    }

    void Clear(string ach, bool storeNow = true)
    {
        SteamUserStats.ClearAchievement(ach);
        if (storeNow) Store();
    }

    bool Meets(Row r, int value)
    {
        return r.op == Op.GE ? (value >= r.threshold)
                             : (value <= r.threshold);
    }

    GUIStyle _h1, _mono, _ok, _no;
    void EnsureStyles()
    {
        if (_h1 == null)
        {
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            _mono = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            _ok = new GUIStyle(GUI.skin.label) { normal = { textColor = new Color(0.2f, 0.8f, 0.3f) }, fontStyle = FontStyle.Bold };
            _no = new GUIStyle(GUI.skin.label) { normal = { textColor = new Color(1f, 0.4f, 0.3f) }, fontStyle = FontStyle.Bold };
        }
    }

    void OnGUI()
    {
        EnsureStyles();

        if (!inited)
        {
            GUI.Box(new Rect(10, 10, 460, 90), "Steam 미초기화");
            GUI.Label(new Rect(20, 40, 440, 22), "steam_appid.txt / 스팀 클라이언트 로그인 / 초기화 중복 여부 확인");
            if (GUI.Button(new Rect(20, 65, 180, 22), "다시 초기화 시도")) { TryInitSteam(); BuildRowsFromTable(); RefreshAll(); }
            return;
        }

        GUILayout.BeginArea(new Rect(10, 10, 780, Screen.height - 20), GUI.skin.box);
        GUILayout.Label($"Steam Achievements Debugger — User: {userName}", _h1);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("오버레이(업적) 열기", GUILayout.Width(160))) SteamFriends.ActivateGameOverlay("Achievements");
        if (GUILayout.Button("전체 새로고침", GUILayout.Width(120))) RefreshAll();
        if (GUILayout.Button("전체 리셋(테스트용)", GUILayout.Width(150)))
        {
            SteamUserStats.ResetAllStats(true); Store(); RefreshAll();
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        scroll = GUILayout.BeginScrollView(scroll);

        foreach (var r in rows)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();

            // 왼쪽: 이름/상태
            GUILayout.BeginVertical(GUILayout.Width(360));
            GUILayout.Label($"{r.displayKo}", _h1);
            string timeStr = r.achieved && r.unlockTime > 0
                ? DateTimeOffset.FromUnixTimeSeconds(r.unlockTime).LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss")
                : "-";
            GUILayout.Label($"ACH: {r.ach}", _mono);
            if (!string.IsNullOrEmpty(r.stat))
            {
                string cond = r.op == Op.GE ? $">= {r.threshold}" : $"<= {r.threshold}";
                GUILayout.Label($"STAT: {r.stat}  (현재 {r.statValue}, 조건 {cond})", _mono);
            }

            GUILayout.Label(r.achieved ? $"달성됨 ({timeStr})" : "미달성", r.achieved ? _ok : _no);
            GUILayout.EndVertical();

            // 오른쪽: 액션 버튼들
            GUILayout.BeginVertical();

            GUILayout.BeginHorizontal();
            // 스탯 조작
            if (!string.IsNullOrEmpty(r.stat))
            {
                if (GUILayout.Button("+1", GUILayout.Width(50))) { AddStat(r.stat, +1); RefreshAll(); }
                if (GUILayout.Button("+10", GUILayout.Width(50))) { AddStat(r.stat, +10); RefreshAll(); }

                if (r.op == Op.GE)
                {
                    if (GUILayout.Button($"임계로({r.threshold})", GUILayout.Width(110)))
                    { SetStat(r.stat, r.threshold); RefreshAll(); }
                }
                else // <=
                {
                    if (GUILayout.Button($"임계로({r.threshold})", GUILayout.Width(110)))
                    { SetStat(r.stat, r.threshold); RefreshAll(); }
                }
            }

            // 업적 해제/락
            if (GUILayout.Button("해제(즉시)", GUILayout.Width(90))) { Unlock(r.ach); RefreshAll(); }
            if (GUILayout.Button("락(테스트)", GUILayout.Width(90))) { Clear(r.ach); RefreshAll(); }

            GUILayout.EndHorizontal();

            // 보스류/즉시형 편의 버튼
            if (r.immediate)
            {
                GUILayout.BeginHorizontal();
                if (!string.IsNullOrEmpty(r.stat))
                {
                    if (GUILayout.Button("보스처치(스탯=1)", GUILayout.Width(140)))
                    { SetStat(r.stat, 1); Unlock(r.ach); RefreshAll(); }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical(); // 버튼 컬럼
            GUILayout.EndHorizontal();

            GUILayout.EndVertical(); // row box
            GUILayout.Space(4);
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}

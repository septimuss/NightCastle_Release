using UnityEngine;

[CreateAssetMenu(menuName = "Steam/Achievement Config")]
public class SteamAchievementConfig : ScriptableObject
{
    [Header("수집형 총 갯수(전부 획득 시 업적)")]
    public int totalStones = 12;   // 프로젝트 실제 값으로 수정
    public int totalBibles = 6;
    public int totalWeapons = 5;
    public int totalMHP = 10;
    public int totalMSP = 10;
    public int totalStamina = 3;

    [Header("적 처치 수 업적")]
    public int kill100Threshold = 100;

    [Header("레벨 업적")]
    public int level10 = 10;
    public int level20 = 20;
    public int level30 = 30;

    [Header("일수 제한 업적")]
    public int dayLimit = 30; // "30일 이내"
}

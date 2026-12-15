using UnityEngine;

public enum GameDifficulty
{
    Normal = 0,
    Easy = 1,
    Hard = 2,
}

public static class DifficultySettings
{
    public static GameDifficulty Normalize(GameDifficulty difficulty)
    {
        return difficulty == GameDifficulty.Easy || difficulty == GameDifficulty.Hard
            ? difficulty : GameDifficulty.Normal;
    }

    // UI order is deliberately different from the stable save values.
    public static GameDifficulty FromSelectionIndex(int index)
    {
        switch (index)
        {
            case 0: return GameDifficulty.Easy;
            case 2: return GameDifficulty.Hard;
            default: return GameDifficulty.Normal;
        }
    }

    public static int ToSelectionIndex(GameDifficulty difficulty)
    {
        switch (Normalize(difficulty))
        {
            case GameDifficulty.Easy: return 0;
            case GameDifficulty.Hard: return 2;
            default: return 1;
        }
    }

    public static string NameKey(GameDifficulty difficulty)
    {
        switch (Normalize(difficulty))
        {
            case GameDifficulty.Easy: return "DIFFICULTY_EASY";
            case GameDifficulty.Hard: return "DIFFICULTY_HARD";
            default: return "DIFFICULTY_NORMAL";
        }
    }

    public static float HpMultiplier(GameDifficulty difficulty)
    {
        switch (Normalize(difficulty))
        {
            case GameDifficulty.Easy: return 0.75f;
            case GameDifficulty.Hard: return 1.25f;
            default: return 1f;
        }
    }

    public static float AttackMultiplier(GameDifficulty difficulty)
    {
        switch (Normalize(difficulty))
        {
            case GameDifficulty.Easy: return 0.80f;
            case GameDifficulty.Hard: return 1.20f;
            default: return 1f;
        }
    }

    public static int ScaleMaxHp(int baseHp, GameDifficulty difficulty)
    {
        return Mathf.Max(1, Mathf.RoundToInt(baseHp * HpMultiplier(difficulty)));
    }

    public static int ScaleAttack(int baseAttack, GameDifficulty difficulty)
    {
        return Mathf.Max(0, Mathf.RoundToInt(baseAttack * AttackMultiplier(difficulty)));
    }
}

[System.Serializable]
public class MagicLevelData
{
    public int magicId;
    public int currentLevel;

    public MagicLevelData()
    {
        magicId = 0;
        currentLevel = 1;
    }

    public MagicLevelData(int id, int level)
    {
        magicId = id;
        currentLevel = level;
    }
}
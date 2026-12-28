
[System.Serializable]
public class Magic
{
    public int magicId;
    public string magicName;
    public EMagicType magicType;
    public int level;
    public int cost;
    public float damageRatio;
    public float atkRatio;
    public float defRatio;
    public int hpRecovery;
    public int spRecovery;
    public float duration;
    public float tick;
}

public enum EMagicType
{
    none,
    holyray,
    heal,
    megido,
    barrier,
    bounce,
    enhance,
    shield,
    transform,
    grace,
    spirit,
    judgment,
}

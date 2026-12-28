
[System.Serializable]
public class Item
{
    public int itemId;
    public EItemType itemType;
    public EItemSubType itemSubType;
    public EStringType itemName;
    public EStringType itemDesc;
    public int itemAtk;
    public int itemDef;
    public int itemMp;
    public int itemMaxHp;
    public int itemMaxSp;
    public int stamina;
    public int hpRecovery;
    public int spRecovery;
    public int cost;
    public int soul;
    public string itemSprite;
    public int itemDefault;
}

public enum EItemType
{
    none,
    stone,
    weapon,
    potion,
    soul,
    body,
    bible,
}
public enum EItemSubType
{
    none,
    Aries,
    Taurus,
    Gemini,
    Cancer,
    Leo,
    Virgo,
    Libra,
    Scorpius,
    Sagittarius,
    Capricorn,
    Aquarius,
    Pisces,
    maxHP,
    maxSP,
    stamina,
    sword,
    spear,
    twohands,
    dagger,
    bow,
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



[System.Serializable]
public class Weapon
{
    public int weaponID;
    public string weaponName;
    public EWeaponType weaponType;
    public int level;
    public int atkValue;
    public int defValue;
}

public enum EWeaponType
{
    none,
    sword,
    spear,
    twohands,
    dagger,
    bow,
}
using UnityEngine;
using UnityEngine.Audio;

public class PlayerCombat : Combat
{
    [Header("Bow Settings")]
    public int bowProjectileId = 0; // 활 발사체 ID
    [Header("Dagger Settings")]
    public int daggerProjectileId = 4; // 활 발사체 ID
    public int daggerBaseDamage = 0; // 단검 기본 데미지
    public float speed = 10f; // 단검 속도
    public override void Start()
    {
        base.Start();
    }
    public void DaggerAttack()
    {
        int damage = daggerBaseDamage + statsManager.stats.atk;
        var runtime = GetComponentInParent<BibleRuntime>();
        if (runtime) runtime.Reveal("dagger");
        RangeAttack(daggerProjectileId, damage, DataBase.Instance.playerController.transform.localScale.x, speed, 0f);
    }
    public void FireBowProjectile(float dir, float speedX, float speedY)
    {
        if (projectiles != null && projectiles.Length > 0)
        {
            int damage = statsManager.stats.atk;
            RangeAttack(bowProjectileId, damage, Mathf.Sign(speedX), Mathf.Abs(speedX), speedY);
        }
    }
    public void PlayAttackSFX(EItemSubType weaponType)
    {
        if (weaponType != DataBase.Instance.equippedWeapon.itemSubType)
        {
            return;
        }
        SoundManager.Instance.PlaySound2D(weaponType.ToString(), 0f, false, SoundType.SFX);
    }
}

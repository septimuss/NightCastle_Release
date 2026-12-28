using System.Collections.Generic;
using UnityEngine;

public class LaserHitbox : PoolAble
{
    public float tickCooldown = 0.2f;
    [Header("AirAddForce")]
    public float addForcePowerX;
    public float addForcePowerY;

    private bool trap;
    private int power; // laserShooter에서 받아오는 변수
    private bool magic; // laserShooter에서 받아오는 변수
    private Dictionary<GameObject, float> lastHitTime = new Dictionary<GameObject, float>();
    private void OnEnable()
    {
        lastHitTime.Clear();
        trap = false;
    }

    public void SetHitBox(int _power, bool _magic, bool fromTrap = false)
    {
        trap = fromTrap;
        power = _power;
        magic = _magic;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("PlayerBody") && !other.CompareTag("Npc")) return;

        if (!lastHitTime.ContainsKey(other.gameObject))
        {
            lastHitTime[other.gameObject] = -tickCooldown;
        }

        if (Time.time - lastHitTime[other.gameObject] >= tickCooldown)
        {
            lastHitTime[other.gameObject] = Time.time;
            if (!trap && SanctuaryZone.Guard(other)) return;
            if (other.TryGetComponent(out StatsManager _statsManager))
            {
                if (_statsManager.IgnoreHit)
                {
                    return;
                }
                if (!_statsManager.IgnoreMeleeDamage)
                {
                    if (magic)
                    {
                        int damage = _statsManager.DamageCaculator(power, _statsManager.stats.def, true, false);
                        _statsManager.TakeDamage(damage, transform.position, addForcePowerX, addForcePowerY, true);
                    }
                    else
                    {
                        int damage = _statsManager.DamageCaculator(power, _statsManager.stats.def, false, false);
                        _statsManager.TakeDamage(damage, transform.position, addForcePowerX, addForcePowerY, false);
                    }
                }
            }
        }
    }
}

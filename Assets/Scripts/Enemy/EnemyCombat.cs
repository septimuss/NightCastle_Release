using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCombat : Combat
{
    [SerializeField] public float attackRange;
    [SerializeField] public float moveSpeed;
    [SerializeField] public bool superArmor;
    public override void Start()
    {
        base.Start();
    }
    // EnemyCombat.cs에 Laser 메서드 오버라이드 추가
    public override void Laser(bool useTarget, int power, Transform target = null)
    {
        if (useTarget)
        {
            if (target != null)
            {
                laser.useTargetTransform = true;
                laser.targetTransform = target;
            }
        }
        else
        {
            laser.useTargetTransform = false;
        }

        // EnemyController에 레이저 등록
        EnemyController enemyController = GetComponentInParent<EnemyController>();
        if (enemyController != null)
        {
            if (!enemyController.activeLasers.Contains(laser))
            {
                enemyController.activeLasers.Add(laser);
            }
        }

        laser.fromTrap = enemyController && enemyController.isBibleTrap;
        laser.StartLaser(power);
    }
}

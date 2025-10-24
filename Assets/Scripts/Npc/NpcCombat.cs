using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcCombat : Combat
{
    public bool isMelee;  // 근접 공격을 하는 캐릭터면 이것만 체크
    public bool isRange;  // 원거리 공격만 하는 캐릭터면 이것만 체크
    public bool isSpecial; // 여기서 제어하지 않는 특수 싸이클의 공격

    NpcController controller;
    public override void Start()
    {
        base.Start();

    }
}

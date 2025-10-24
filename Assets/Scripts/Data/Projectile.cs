using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct Projectile
{
    public int id;
    public GameObject prefab;
    public Transform[] muzzle;
}

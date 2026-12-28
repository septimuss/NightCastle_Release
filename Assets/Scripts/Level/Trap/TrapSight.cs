
using UnityEngine;

public class TrapSight : MonoBehaviour
{
    [HideInInspector] public bool triggered;

    [Header("시야를 사용한 트랩 발사체")]
    [SerializeField] public string projectileName;
    [SerializeField] public Transform muzzle;
    [SerializeField] public int damage;
    [SerializeField] public float speedX;
    [SerializeField] public float speedY;


    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            triggered = true;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            triggered = false;
        }
    }
    public void TrapProjectileShoot()
    {
        var projectile = ObjectPoolManager.instance.GetGo(projectileName, muzzle.position);
        ProjectileController projectileController = projectile.GetComponent<ProjectileController>();
        projectileController.FromTrap = true;
        projectileController.ShootProjectile(damage, 1f, speedX, speedY);
    }
}

using UnityEngine;

public class AngelSpecial : StateMachineBehaviour
{
    [SerializeField] private int firstId;
    [SerializeField] private int secondId;
    [SerializeField] private int thirdId;
    [SerializeField] private float firstAttackDelay;
    [SerializeField] private float secondAttackDelay;
    [SerializeField] private float thirdAttackDelay;

    private float firstTimer;
    private float secondTimer;
    private float thirdTimer;
    private EnemyController controler;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controler == null)
        {
            animator.transform.parent.TryGetComponent(out controler);
        }
        firstTimer = firstAttackDelay;
        secondTimer = secondAttackDelay;
        thirdTimer = thirdAttackDelay;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (firstTimer <= 0)
        {
            for (int i = 0; i < controler.enemyCombat.projectiles[firstId].muzzle.Length; i++)
            {
                Transform muzzle = controler.enemyCombat.projectiles[firstId].muzzle[i];
                controler.enemyCombat.SinglePositionAttack(0, controler.enemyCombat.projectiles[firstId].prefab.name, 0, muzzle.position);
                controler.ShakeCamera();
            }
            firstTimer = 999f;
        }
        else
        {
            firstTimer -= Time.deltaTime;
        }
        if (secondTimer <= 0 && controler.enemyCombat.projectiles.Length > 1)
        {
            for (int i = 0; i < controler.enemyCombat.projectiles[secondId].muzzle.Length; i++)
            {
                Transform muzzle = controler.enemyCombat.projectiles[secondId].muzzle[i];
                controler.enemyCombat.SinglePositionAttack(0, controler.enemyCombat.projectiles[secondId].prefab.name, 0, muzzle.position);
            }
            secondTimer = 999f;
        }
        else
        {
            secondTimer -= Time.deltaTime;
        }
        if (thirdTimer <= 0 && controler.enemyCombat.projectiles.Length > 1)
        {
            for (int i = 0; i < controler.enemyCombat.projectiles[thirdId].muzzle.Length; i++)
            {
                Transform muzzle = controler.enemyCombat.projectiles[thirdId].muzzle[i];
                controler.enemyCombat.SinglePositionAttack(0, controler.enemyCombat.projectiles[thirdId].prefab.name, 0, muzzle.position);
            }
            thirdTimer = 999f;
        }
        else
        {
            thirdTimer -= Time.deltaTime;
        }
    }
}

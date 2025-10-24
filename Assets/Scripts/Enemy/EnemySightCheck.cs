using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySightCheck : MonoBehaviour
{
    public Collider2D target;
    private LayerMask layerMask;
    private Collider2D observedEnemy;
    [SerializeField] public bool npcPriority = false;
    [SerializeField] private bool ignoreGround;

    public bool targetable;

    private void Awake()
    {
        if (ignoreGround)
        {
            layerMask = LayerMask.GetMask("Player", "Npc");
        }
        else
        {
            layerMask = LayerMask.GetMask("Ground", "Player", "Npc");
        }
    }
    private void FixedUpdate()
    {
        if (observedEnemy != null)
        {
            SightCheck(observedEnemy);
        }
    }


    // trigger에 신규진입한 enock,npc를 DistanceCheck에서 더 가까운 애인지 검사해서 가까우면 observedEnemy로 등록한다.
    // observedEnemy는 update루프를 돌면서 계속 SightCheck를 하고, ground가 검출되면 observedEnemy에서 제외시킨다.
    // trigger를 벗어나는 순간 어느쪽이던 다 제외한다.
    private void SightCheck(Collider2D target)
    {
        Vector2 rayPoint = new Vector2(gameObject.transform.position.x * gameObject.transform.localScale.x, gameObject.transform.position.y);
        Vector2 targetPoint = new Vector2(target.transform.position.x, target.transform.position.y + target.offset.y);
        RaycastHit2D ray = Physics2D.Linecast(rayPoint, targetPoint, layerMask);
        Debug.DrawLine(rayPoint, targetPoint, new Color(1, 1, 1));
        if (ray.collider != null)
        {
            if (ray.collider.CompareTag("PlayerBody") | ray.collider.CompareTag("Npc"))
            {
                targetable = true;
                this.target = ray.collider;
            }
            else if (ray.collider.CompareTag("Ground"))
            {
                targetable = false;
                this.target = null;
            }
        }
    }

    private void DistanceCheck(Collider2D target)
    {
        if (observedEnemy != null)
        {
            Vector2 rayPoint = new Vector2(gameObject.transform.position.x * gameObject.transform.localScale.x, gameObject.transform.position.y);
            Vector2 targetPoint = new Vector2(target.transform.position.x, target.transform.position.y + target.offset.y);
            RaycastHit2D ray = Physics2D.Linecast(rayPoint, targetPoint, layerMask);
            float distanceNew = Vector2.Distance(rayPoint, ray.point);
            float distanceOld = Vector2.Distance(rayPoint, observedEnemy.transform.position);
            if (distanceNew < distanceOld)
            {
                observedEnemy = target;
            }
        }
        else
        {
            observedEnemy = target;
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (npcPriority)
        {
            if (collision.CompareTag("Npc"))
            {
                observedEnemy = collision;
            }
            else if (collision.CompareTag("PlayerBody"))
            {
                observedEnemy = collision;
            }
        }
        else
        {
            if (collision.CompareTag("PlayerBody"))
            {
                observedEnemy = collision;
            }
        }

    }
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (npcPriority)
        {
            if (collision.CompareTag("Npc"))
            {
                observedEnemy = collision;
            }
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody") | collision.CompareTag("Npc"))
        {
            observedEnemy = null;
            target = null;
        }
    }
}

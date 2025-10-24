using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlockCheck : MonoBehaviour
{
    [SerializeField] float blockRayLength;
    [SerializeField] float blockRayoffsetY;
    [SerializeField] float CliffRayLength;
    [SerializeField] float CliffRayoffsetX;

    public bool blocked;
    public bool cliff;

    private Rigidbody2D body;
    private LayerMask mask;
    private int dir;

    private void Awake()
    {
        if(TryGetComponent(out Rigidbody2D _body))
        {
            body = _body;
        }
        mask = LayerMask.GetMask("Ground");
    }
    public void DirCheck()
    {
        if (body.linearVelocity.x < 0f)
        {
            dir = -1;
        }
        else if (body.linearVelocity.x > 0f)
        {
            dir = 1;
        }
        else
        {
            dir = 0;
        }
    }
    public void BlockedCheck()
    {
        DirCheck();
        if(dir != 0)
        {
            Vector2 rayPoint = new Vector2(transform.position.x, transform.position.y + blockRayoffsetY);
            RaycastHit2D ray = Physics2D.Raycast(rayPoint, Vector2.right * dir, blockRayLength, mask);
            Debug.DrawRay(rayPoint, Vector2.right * transform.localScale.x, new Color(0, 1, 1));
            if (ray.collider != null)
            {
                blocked = true;
            }
            else
            {
                blocked = false;
            }
        }
        else
        {
            Vector2 rayPoint = new Vector2(transform.position.x, transform.position.y + blockRayoffsetY);
            RaycastHit2D ray = Physics2D.Raycast(rayPoint, Vector2.right * transform.localScale.x, blockRayLength, mask);
            Debug.DrawRay(rayPoint, Vector2.right * transform.localScale.x, new Color(0, 1, 1));
            if (ray.collider != null)
            {
                blocked = true;
            }
            else
            {
                blocked = false;
            }
        }
    }
    public void CliffCheck()
    {
        DirCheck();
        if(dir != 0)
        {
            Vector2 rayPoint = new Vector2(transform.position.x + (CliffRayoffsetX * dir), transform.position.y);
            RaycastHit2D ray = Physics2D.Raycast(rayPoint, Vector2.down, CliffRayLength, mask);
            Debug.DrawRay(rayPoint, Vector2.down, new Color(1, 0, 0));
            if (ray.collider != null)
            {
                cliff = false;
            }
            else
            {
                cliff = true;
            }
        }
        else
        {
            Vector2 rayPoint = new Vector2(transform.position.x + (CliffRayoffsetX * transform.localScale.x), transform.position.y);
            RaycastHit2D ray = Physics2D.Raycast(rayPoint, Vector2.down, CliffRayLength, mask);
            Debug.DrawRay(rayPoint, Vector2.down, new Color(1, 0, 0));
            if (ray.collider != null)
            {
                cliff = false;
            }
            else
            {
                cliff = true;
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcSightCollider : MonoBehaviour
{
    private NpcController controller;

    private void Start()
    {
        controller = GetComponentInParent<NpcController>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            controller.target = collision;
        }
    }
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            controller.target = collision;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            controller.target = null;
        }
    }
}

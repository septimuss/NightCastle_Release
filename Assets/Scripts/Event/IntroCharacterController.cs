using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IntroCharacterController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float runSpeed;


    private Vector3 speed;

    void Start()
    {
        animator.SetBool("run", true);
        speed = new Vector3(runSpeed, 0f, 0f);
    }
    private void FixedUpdate()
    {
        transform.Translate(speed);
    }
}

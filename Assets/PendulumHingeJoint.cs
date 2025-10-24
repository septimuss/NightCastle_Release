using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PendulumHingeJoint : MonoBehaviour
{
    private Rigidbody2D body;
    [SerializeField] float leftPushRange;
    [SerializeField] float rightPushRange;
    [SerializeField] float velocity;
    [SerializeField] bool initDirection;

    private void Awake()
    {
        if(TryGetComponent(out Rigidbody2D _body))
        {
            body = _body;
        }
    }
    private void Start()
    {
        if (initDirection)
        {
            body.angularVelocity = velocity;
        }
        else
        {
            body.angularVelocity = velocity * -1f;
        }
    }
    private void Update()
    {
        Push();
    }
    public void Push()
    {
        if(transform.rotation.z > 0f && transform.rotation.z < rightPushRange && (body.angularVelocity > 0f) && body.angularVelocity < velocity)
        {
            body.angularVelocity = velocity;
        }
        else if (transform.rotation.z < 0f && transform.rotation.z > leftPushRange && (body.angularVelocity < 0f) && body.angularVelocity > velocity * -1f)
        {
            body.angularVelocity = velocity * -1f;
        }
    }
}

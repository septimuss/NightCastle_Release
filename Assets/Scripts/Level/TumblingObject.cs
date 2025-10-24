using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TumblingObject : MonoBehaviour
{
    public InteractionManager interaction;
    public float forceX;
    public float forceY;
    private void OnEnable()
    {
        if (interaction != null)
        {
            interaction.OnInteractionTriggered += HandleInteraction;
        }
    }

    private void OnDisable()
    {
        if (interaction != null)
        {
            interaction.OnInteractionTriggered -= HandleInteraction;
        }
    }
    private void HandleInteraction()
    {
        Thumbling();
    }
    private void Thumbling()
    {
        if(DataBase.Instance.playerController != null)
        {
            if(DataBase.Instance.playerController.gameObject.TryGetComponent(out Rigidbody2D rb))
            {
                rb.AddForce(new Vector2(forceX, forceY));
            }
            DataBase.Instance.playerController.JumpStart();
        }
    }
}

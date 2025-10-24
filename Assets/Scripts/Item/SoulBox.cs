using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoulBox : MonoBehaviour
{
    [SerializeField] private InteractionManager interaction;
    [SerializeField] private int minSoul;
    [SerializeField] private int maxSoul;
    public Sprite openBox;
    private SpriteRenderer spriteRenderer;
    public ParticleSystem particle;

    private void Awake()
    {
        if(TryGetComponent(out SpriteRenderer _sprite))
        {
            spriteRenderer = _sprite;
        }
    }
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
        interaction.triggercollider.enabled = false;
        OpenBox();
    }
    private void OpenBox()
    {
        DataBase.Instance.CreateSoul(transform.position, minSoul, maxSoul);
        spriteRenderer.sprite = openBox;
        particle.Stop();
    }
}

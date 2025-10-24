using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlashSprite : MonoBehaviour
{
    [SerializeField] private Color _flashColor = Color.white;
    [SerializeField] private float _flashTime = 0.5f;

    private SpriteRenderer sptite;
    private Material flashMaterial;
    private Coroutine _damageCoroutine;

    private void Awake()
    {
        if(TryGetComponent(out SpriteRenderer _sprite))
        {
            sptite = _sprite;
            Init();
        }
    }

    private void Init()
    {
        flashMaterial = sptite.material;
    }

    public void CallDamageFlash()
    {
        _damageCoroutine = StartCoroutine(DamageFlasher());
    }

    private IEnumerator DamageFlasher()
    {
        SetFlashColor();
        //Lerp the flash amount
        float currentFlashAmount = 0f;
        float elapsedTime = 0f;
        while(elapsedTime < _flashTime)
        {
            elapsedTime += Time.deltaTime;
            currentFlashAmount = Mathf.Lerp(1f, 0f, (elapsedTime / _flashTime));
            SetFlashAmount(currentFlashAmount);
            yield return null;
        }
    }

    private void SetFlashColor()
    {
        flashMaterial.SetColor("_FlashColor", _flashColor);
    }

    private void SetFlashAmount(float _amount)
    {
        flashMaterial.SetFloat("_FlashAmount", _amount);
    }
}

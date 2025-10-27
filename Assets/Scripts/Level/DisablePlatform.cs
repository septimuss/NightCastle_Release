using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DisablePlatform : MonoBehaviour
{
    public float disableTimer;
    public float enableTimer;
    public float fadeTimer;
    private SpriteRenderer img;
    private BoxCollider2D box;

    private void Awake()
    {
        if(TryGetComponent(out SpriteRenderer _sprite))
        {
            img = _sprite;
        }
        if (TryGetComponent(out BoxCollider2D _box))
        {
            box = _box;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("PlayerBody"))
        {
            if (collision.gameObject.TryGetComponent(out PlayerGroundCheck _groundcheck))
            {
                if (_groundcheck.grounded)
                {
                    StartCoroutine(DisableObject());
                }
            }
        }
    }
    IEnumerator DisableObject()
    {
        yield return new WaitForSeconds(disableTimer);
        Color imgColor = img.color;
        while(imgColor.a > 0f)
        {
            imgColor.a -= Time.deltaTime / fadeTimer;
            img.color = imgColor;
            yield return null;
        }
        box.enabled = false;
        StartCoroutine(EnableObject());
    }
    IEnumerator EnableObject()
    {
        yield return new WaitForSeconds(enableTimer);
        Color imgColor = img.color;
        while (imgColor.a < 1f)
        {
            imgColor.a += Time.deltaTime / fadeTimer;
            img.color = imgColor;
            yield return null;
        }
        box.enabled = true;
    }
}

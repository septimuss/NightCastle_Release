using UnityEngine;

public class ShopOpenCheck : MonoBehaviour
{
    [SerializeField] private string shopId;
    private void Awake()
    {
        if (DataBase.Instance.IsShopOpened(shopId))
        {
            gameObject.SetActive(true);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}

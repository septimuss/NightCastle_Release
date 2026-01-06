using System.Collections.Specialized;
using UnityEngine;

public class ItemInfo : MonoBehaviour
{
    [SerializeField] public int itemId;
    [SerializeField] private Collider2D itemCollider; // 트리거 콜라이더
    [Header("ItemInfo")]
    public Item thisItem;

    private SpriteRenderer itemSprite;
    private ItemRespawnManager itemRespawnManager;
    private BodyItemId uniqueId;
    private bool _consumed = false; // 트리거 중복 호출에 대한 가드용

    private void Awake()
    {
        TryGetComponent(out itemSprite);
    }

    private void Start()
    {
        SettingItemData(itemId);
        if (itemCollider != null) itemCollider.enabled = true;
    }

    public void SettingItemData(int _id)
    {
        if (Parser.Instance.itemDict.TryGetValue(_id, out thisItem))
        {
            if (itemSprite != null)
                itemSprite.sprite = Parser.Instance.GetSprite(thisItem.itemSprite, Parser.Instance.itemSprites);
        }
        if (thisItem.itemType == EItemType.body)
        {
            if (itemRespawnManager == null) itemRespawnManager = GetComponentInParent<ItemRespawnManager>();
            TryGetComponent(out uniqueId);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_consumed) return;                // 1) 재진입 가드
        if (!collision.CompareTag("PlayerBody") || itemCollider == null || !itemCollider.enabled) return;
        _consumed = true;                     // 2) 가드 즉시 세움
                                              // 3) 필요한 값 캐시
        string name = Parser.Instance.FindStringByEnum(thisItem.itemName.ToString());
        string desc = Parser.Instance.FindStringByEnum(thisItem.itemDesc.ToString());
        if (itemCollider != null) itemCollider.enabled = false; // 4) 즉시 비활성 (중복 Enter 차단 창구 축소)

        // 주의: soul 처리는 SoulInfo가 전담. 여기서는 soul을 다루지 않음.
        switch (thisItem.itemType)
        {
            case EItemType.potion:
                SoundManager.Instance.PlaySound2D("getCommon", 0f, false, SoundType.SFX);
                DataBase.Instance.CalculateCurrentHp(thisItem.hpRecovery);
                DataBase.Instance.CalculateCurrentSp(thisItem.spRecovery);
                break;

            case EItemType.body:
                DataBase.Instance.AddBodyItem(thisItem.itemId);
                if (itemRespawnManager != null)
                {
                    itemRespawnManager.OnPicked(uniqueId.id);
                }
                if (EItemSubType.maxHP == thisItem.itemSubType)
                {
                    // if (SteamAchievementManager.I != null) SteamAchievementManager.I.AddMaxHP(1);
                    DataBase.Instance.CalculateMaxHP(thisItem.itemMaxHp);
                    DataBase.Instance.CalculateCurrentHp(thisItem.itemMaxHp);
                }
                if (EItemSubType.maxSP == thisItem.itemSubType)
                {
                    // if (SteamAchievementManager.I != null) SteamAchievementManager.I.AddMaxSP(1);
                    DataBase.Instance.CalculateMaxSP(thisItem.itemMaxSp);
                    DataBase.Instance.CalculateCurrentSp(thisItem.itemMaxSp);
                }
                if (EItemSubType.stamina == thisItem.itemSubType)
                {
                    // if (SteamAchievementManager.I != null) SteamAchievementManager.I.AddStamina(1);
                    DataBase.Instance.staminaManager.AddMaxStaminaPoints(1);
                }
                InGameUIManager.Instance.ItemUI.ItemDisplaySetting(
                    itemSprite != null ? itemSprite.sprite : null, name, desc);
                break;


            case EItemType.stone:
                // if (SteamAchievementManager.I != null)
                // {
                //     SteamAchievementManager.I.AddStone(1);
                //     if (thisItem.itemId == 1)
                //     {
                //         DataBase.Instance.staminaManager.AddMaxStaminaPoints(1);
                //         SteamAchievementManager.I.AddStamina(1);
                //     }
                // }
                if (thisItem.itemId == 1)
                {
                    // 스태미너 보너스 자체는 계속 적용
                    DataBase.Instance.staminaManager.AddMaxStaminaPoints(1);
                }
                ItemDisplayActive(name, desc);
                DataBase.Instance.EquipStone();
                break;

            case EItemType.bible:
                // if (SteamAchievementManager.I != null) SteamAchievementManager.I.AddBible(1);
                ItemDisplayActive(name, desc);
                break;

            case EItemType.weapon:
                // if (SteamAchievementManager.I != null) SteamAchievementManager.I.AddWeapon(1);
                ItemDisplayActive(name, desc);
                break;

            default:
                // 기타 타입 공통 처리
                ItemDisplayActive(name, desc);
                break;
        }
        // 아이템 획득 결과를 기준으로 업적/Stat 재계산
        if (SteamAchievementManager.I != null)
        {
            SteamAchievementManager.I.RefreshItemCollectionStats();
        }
        gameObject.SetActive(false);
    }

    public void ItemDisplayActive(string name, string desc)
    {
        if (!DataBase.Instance.inventoryItems.ContainsKey(thisItem.itemId))
        {
            DataBase.Instance.inventoryItems.Add(thisItem.itemId, thisItem);
            InGameUIManager.Instance.ItemUI.ItemDisplaySetting(itemSprite != null ? itemSprite.sprite : null, name, desc);
        }
        else
        {
            Debug.LogWarning($"이미 보유 중인 아이템입니다. ItemId: {thisItem.itemId}");
        }
    }
}

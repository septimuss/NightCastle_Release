using UnityEngine;

public class SoulGaugeBinder : MonoBehaviour
{
    [SerializeField] private SoulGaugeUI soulGaugeUI;

    private void Reset()
    {
        if (!soulGaugeUI) soulGaugeUI = GetComponent<SoulGaugeUI>();
    }

    private void Update()
    {
        if (!soulGaugeUI) return;
        if (DataBase.Instance == null || DataBase.Instance.playerController == null) return;

        float cur = DataBase.Instance.currentSoul;
        float max = DataBase.Instance.maxSoul;

        soulGaugeUI.SetSoul(cur, max);
    }
}

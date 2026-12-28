using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Laser : MonoBehaviour
{
    [SerializeField] private LineRenderer laser;
    [SerializeField] private Transform fire;
    [SerializeField] private EnemySightCheck sight;

    private float colora;
    public static void ResetStatues()
    {
        foreach (var statue in FindObjectsByType<Laser>(FindObjectsSortMode.None))
            if (statue && statue.laser) statue.OnEnable();
    }
    private static bool Hidden => BibleRuntime.Current && BibleRuntime.Current.GraceActive;



    private void OnEnable()
    {
        if (sight) sight.statue = true;
        if (!laser) return;
        laser.enabled = false;
        laser.startColor = laser.endColor = Color.white;
        laser.startWidth = 0f;
        laser.endWidth = 0f;
        colora = 1f;
    }

    private void FixedUpdate()
    {
        if (!Hidden && sight && sight.target && !DataBase.Instance.nightBossActive)
        {
            float value = 0f;
            laser.enabled = true;
            laser.SetPosition(0, fire.position);
            Vector2 targetpos = new Vector2(sight.target.transform.position.x, sight.target.transform.position.y + sight.target.offset.y);
            laser.SetPosition(1, targetpos);
            if(laser.endWidth < 0.2f)
            {
                value += Time.fixedDeltaTime * 0.05f;
                laser.startWidth += value;
                laser.endWidth += value;
                colora -= Time.fixedDeltaTime * 0.1f;
                laser.startColor = new Color(1f, colora, colora, 1f);
                laser.endColor = new Color(1f, colora, colora, 1f);
            }
            else
            {
                WorldTime.NightEnemySpawnManager manager = FindAnyObjectByType<WorldTime.NightEnemySpawnManager>();
                if (!Hidden && manager && !manager.nightBossActive)
                {
                    manager.CreateNightBoss();
                }
            }
        }
        else
        {
            laser.startWidth = 0f;
            laser.endWidth = 0f;
            colora = 1f;
            laser.enabled = false;
        }
    }
}

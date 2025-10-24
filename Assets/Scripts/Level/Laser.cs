using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Laser : MonoBehaviour
{
    [SerializeField] private LineRenderer laser;
    [SerializeField] private Transform fire;
    [SerializeField] private EnemySightCheck sight;

    private float colora;


    private void OnEnable()
    {
        laser.startWidth = 0f;
        laser.endWidth = 0f;
        colora = 1f;
    }

    private void FixedUpdate()
    {
        if (sight.target && !DataBase.Instance.nightBossActive)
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
                if (!manager.nightBossActive)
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

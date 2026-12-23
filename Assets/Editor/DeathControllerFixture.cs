using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Instantiated only by the batch test in an empty Play Mode scene. Keep managers
// and enemy AI dormant so startup cannot load a save, start a fight or reach Steam.
internal sealed class DeathControllerFixture
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
    readonly GameObject storage = new GameObject("Dormant test services");
    readonly InGameUIManager ui;
    readonly DataBase data;

    public DeathControllerFixture()
    {
        if (!Application.isBatchMode || SteamAchievementManager.I || InGameUIManager.HasInstance)
            throw new Exception("Expected isolated test scene");
        storage.SetActive(false);
        ui = storage.AddComponent<InGameUIManager>();
        ui.bossUI = storage.AddComponent<BossHpBar>();
        ui.bossUI.canvas = storage.AddComponent<CanvasGroup>();
        typeof(InGameUIManager).GetField("instance", Static).SetValue(null, ui);
        data = storage.AddComponent<DataBase>();
        typeof(Singleton<DataBase>).GetField("instance1", Static).SetValue(null, data);
        var sound = storage.AddComponent<SoundManager>();
        typeof(Singleton<SoundManager>).GetField("instance1", Static).SetValue(null, sound);
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/SFX/Battle/enemyDead.wav");
        typeof(SoundManager).GetField("mClipsDictionary",Private).SetValue(sound,
            new Dictionary<string,AudioClip> { { "enemyDead",clip } });
    }

    public DeathCompletion Kill(EnemyController source, Sprite sprite, int variation, bool silent=false, bool unavailable=false)
    {
        var enemy = Object.Instantiate(source, storage.transform);
        enemy.gameObject.SetActive(false);
        enemy.Awake();
        var model = new GameObject("Sprite");
        var r = model.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.flipX = (variation & 1)!=0;
        r.flipY = (variation & 2)!=0;
        model.transform.localScale = new Vector3((variation & 4)!=0 ? -1:1,1,1);
        model.transform.rotation = Quaternion.Euler(0,0,variation*4);
        enemy.activeSprite = model;
        enemy.animator = model.AddComponent<Animator>();
        enemy.animator.runtimeAnimatorController = source.sprites[0].GetComponent<Animator>().runtimeAnimatorController;
        enemy.effect = model.AddComponent<FXManager>();
        var pose = (DeathVisualSnapshot)typeof(EnemyController).GetField("deathPose", Private).GetValue(enemy);
        pose.Bind(model);
        pose.Capture();
        if (variation%2==0) r.sprite = null;
        int notifications=0, returns=0;
        enemy.Pool = new UnityEngine.Pool.ObjectPool<GameObject>(()=>null,actionOnRelease:_=>returns++);
        enemy.OnDeadEvent += () => notifications++;
        enemy.statsManager.stats.currentHp=0;
        enemy.disableDropOnDeath=true;
        ui.bossUI.canvas.alpha=1;
        if (silent) enemy.Dead(false,false);
        else typeof(EnemyController).GetMethod("FixedUpdate",Private).Invoke(enemy,null);
        enemy.Dead(false,false);
        var result = enemy.DeathResult;
        if (notifications!=1 || result==null || result.Done!=(silent || unavailable) || model.activeSelf ||
            returns!=(source.isBoss?0:1) || (source.isBoss && ui.bossUI.canvas.alpha!=0))
            throw new Exception("Death contract failed " + source.name);
        if (source.bossName==EStringType.NAME_NIGHTKING && source.isBoss && !data.IsBossDefeated("NightBoss"))
            throw new Exception("NightBoss flag missing");
        Object.Destroy(enemy.gameObject);
        Object.Destroy(model);
        return result;
    }
}

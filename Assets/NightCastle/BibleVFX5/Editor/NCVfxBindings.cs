// Source fragments are embedded so the Editor has no external dependencies.
internal static class NCVfxBindings
{
    internal static readonly string[] Paths = { "Assets/Scripts/Player/PlayerController.cs", "Assets/Scripts/Combat/ProjectileController.cs" };
    internal sealed class Rule
    {
        public readonly int Target;
        public readonly string Before, After;
        public Rule(int file, string oldText, string newText)
        {
            Target = file;
            Before = oldText.Replace("\r\n", "\n");
            After = newText.Replace("\r\n", "\n");
        }
    }
    public static readonly Rule[] Rules = {
        new Rule(0, @"                if (fxManager != null)
                {
                    fxManager.PlayFX(""Fx_Heal"", transform.position, attach: true);
                }", @"                var prayerView = NCVfxStatus.Begin(this, effectManager, 26, instantRatio);
                GameObject legacyRegen = null;
                if (!prayerView && fxManager != null)
                {
                    fxManager.PlayFX(""Fx_Heal"", transform.position, attach: true);
                }"),
        new Rule(0, @"                        if (fxManager != null)
                        {
                            fxManager.CreateParticle(""Regene"", fxManager.fxNode, attach: true);
                        }", @"                        if (!prayerView && fxManager != null)
                        {
                            legacyRegen = fxManager.CreateParticle(""Regene"", fxManager.fxNode, attach: true);
                        }"),
        new Rule(0, @"                        int amount = healPerTick + (tickIndex++ < extraTicks ? 1 : 0);
                        if (amount > 0 && db.playerStats.currentHp > 0) db.CalculateCurrentHp(amount);
                    },
                    RegeneClear,
                    scheduledTicks: HealTickCount));", @"                        int amount = healPerTick + (tickIndex++ < extraTicks ? 1 : 0);
                        int priorHp = db.playerStats.currentHp;
                        if (amount > 0 && db.playerStats.currentHp > 0) db.CalculateCurrentHp(amount);
                        if (prayerView && db.playerStats.currentHp > priorHp)
                            prayerView.HealTick(tickIndex == HealTickCount);
                    },
                    () =>
                    {
                        if (prayerView) prayerView.EndHeal(tickIndex >= HealTickCount);
                        RegeneClear(legacyRegen);
                    },
                    scheduledTicks: HealTickCount));"),
        new Rule(0, @"                if (fxManager != null)
                {
                    fxManager.PlayFX(""Fx_Exile"", transform.position, attach: true);
                }", @"                var riskView = NCVfxStatus.Begin(this, effectManager, 30, mpRatio);
                double riskStart = Time.timeAsDouble;
                if (!riskView && fxManager != null)
                {
                    fxManager.PlayFX(""Fx_Exile"", transform.position, attach: true);
                }"),
        new Rule(0, @"                    () => db.BeginSacrifice(context.AtkRatio, context.DefRatio, mpRatio),
                    null,
                    db.EndSacrifice));", @"                    () => db.BeginSacrifice(context.AtkRatio, context.DefRatio, mpRatio),
                    null,
                    () =>
                    {
                        db.EndSacrifice();
                        if (riskView) riskView.EndRisk(Time.timeAsDouble - riskStart + .04 >= duration);
                    }));"),
        new Rule(0, @"    private void RegeneClear()
    {
        if (InGameUIManager.HasInstance && InGameUIManager.Instance != null)
        {
            InGameUIManager.Instance.ShowRegeneIcon(false);
        }

        if (fxManager != null)
        {
            fxManager.Clear();
        }
    }", @"    private void RegeneClear(GameObject legacyRegen)
    {
        if (InGameUIManager.HasInstance && InGameUIManager.Instance != null)
        {
            InGameUIManager.Instance.ShowRegeneIcon(false);
        }

        if (legacyRegen && legacyRegen.activeSelf && fxManager && fxManager.fxNode &&
            legacyRegen.transform.parent == fxManager.fxNode)
        {
            // Release only the legacy prayer. Preserve unrelated FX and dash trails.
            if (legacyRegen.TryGetComponent(out PoolAble pool) && pool.Pool != null)
                pool.ReleaseObject();
            else legacyRegen.SetActive(false);
        }
    }"),
        new Rule(1, @"    public BibleProjectileRuntimeState BibleState => bibleRuntimeState;", @"    public BibleProjectileRuntimeState BibleState => bibleRuntimeState;
    private NCVfxProjectile bibleVfxView;"),
        new Rule(1, @"                activeShields.Add(this);
            }
        }
        if (gameObject.activeSelf)
        {
            init = true;
        }", @"                activeShields.Add(this);
            }
        }
        bibleVfxView = NCVfxProjectile.Bind(this, context);
        if (gameObject.activeSelf)
        {
            init = true;
        }"),
        new Rule(1, @"        blocking = false;
        activeShields.Remove(this);
        shot.CleanUp();
        CleanUp();", @"        blocking = false;
        activeShields.Remove(this);
        if (bibleVfxView) bibleVfxView.ShieldFlash(true);
        shot.CleanUp();
        CleanUp();"),
        new Rule(1, @"    public void ResetBibleRuntimeState()
    {
        CaptureInitialDefaults();

        OrbitOwner = null;", @"    public void ResetBibleRuntimeState()
    {
        if (bibleVfxView) bibleVfxView.StopVisual();
        bibleVfxView = null;
        CaptureInitialDefaults();

        OrbitOwner = null;"),
        new Rule(1, @"            if (count > lifeTime && !(spineBomb && lifeTime <= 0f))
            {
                if (!spineBomb && !areaDamage && !string.IsNullOrEmpty(chainProjectile))
                {
                    ChainProjectile();
                }
                CleanUp();
                return;", @"            if (count > lifeTime && !(spineBomb && lifeTime <= 0f))
            {
                if (!spineBomb && !areaDamage && !string.IsNullOrEmpty(chainProjectile))
                {
                    // Suppress only the stock visual burst for a timed-out Bible shield.
                    bool customExpiry = bibleVfxView && chainProjectile == ""Fx_Explosion"" &&
                        BibleState.MagicId == 28 && bibleVfxView.ShieldFlash(false);
                    if (!customExpiry) ChainProjectile();
                }
                CleanUp();
                return;")
    };
}

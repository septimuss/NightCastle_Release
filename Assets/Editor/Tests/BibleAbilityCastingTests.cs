#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NightCastle.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace NightCastle.Editor.Tests
{
    public class BibleAbilityCastingTests
    {
        // 테스트 전용 키: 배포 enum / BibleAbilityRuleCatalog / BibleAbilityHandlerRegistry에 포함되지 않는다.
        private const BibleAbilityEffectKey TestPowerMultiplierKey = (BibleAbilityEffectKey)9001;

        private string projectRoot;
        private Dictionary<int, Item> projectItems;
        private Dictionary<(int, int), Magic> projectMagics;
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            projectItems = BibleAbilityValidator.LoadProjectItems(projectRoot);
            projectMagics = BibleAbilityValidator.LoadProjectMagics(projectRoot);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }

            createdObjects.Clear();
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        #region Test Doubles

        private sealed class RecordingPlayerCombat : PlayerCombat
        {
            public readonly List<RecordedSingleAttack> SingleAttacks = new List<RecordedSingleAttack>();
            public readonly List<RecordedRangeAttack> RangeAttacks = new List<RecordedRangeAttack>();
            public readonly List<ProjectileController> ConfiguredProjectiles = new List<ProjectileController>();
            public Func<ProjectileController> ProjectileFactory;

            public struct RecordedSingleAttack
            {
                public int Damage;
                public string ProjectileName;
                public float Dir;
                public Vector2 Pos;
            }

            public struct RecordedRangeAttack
            {
                public int ProjectileId;
                public int Damage;
                public float Dir;
                public float SpeedX;
                public float SpeedY;
            }

            public override void SinglePositionAttack(
                int _damage,
                string _projectileName,
                float _dir,
                Vector2 _pos,
                string _fxName,
                Quaternion? _rot,
                Action<ProjectileController> onProjectileSpawned)
            {
                SingleAttacks.Add(new RecordedSingleAttack
                {
                    Damage = _damage,
                    ProjectileName = _projectileName,
                    Dir = _dir,
                    Pos = _pos
                });

                if (ProjectileFactory != null && onProjectileSpawned != null)
                {
                    ProjectileController proj = ProjectileFactory();
                    if (proj != null)
                    {
                        proj.power = _damage;
                        onProjectileSpawned(proj);
                        ConfiguredProjectiles.Add(proj);
                    }
                }
            }

            public override void RangeAttack(
                int _id,
                int _damage,
                float _dir,
                float _x,
                float _y,
                Action<ProjectileController> onProjectileSpawned)
            {
                RangeAttacks.Add(new RecordedRangeAttack
                {
                    ProjectileId = _id,
                    Damage = _damage,
                    Dir = _dir,
                    SpeedX = _x,
                    SpeedY = _y
                });

                if (ProjectileFactory != null && onProjectileSpawned != null)
                {
                    ProjectileController proj = ProjectileFactory();
                    if (proj != null)
                    {
                        proj.power = _damage;
                        onProjectileSpawned(proj);
                        ConfiguredProjectiles.Add(proj);
                    }
                }
            }
        }

        private sealed class RecordingOrbitProjectile : OrbitProjectile
        {
            public readonly List<int> ActivatedPowers = new List<int>();
            public readonly List<ProjectileController> ConfiguredProjectiles = new List<ProjectileController>();
            public int SimulatedBarrierCount = 4;
            public bool SucceedActivation = true;
            public Func<ProjectileController> ProjectileFactory;

            public override bool TryActiveBarrier(int power, Action<ProjectileController> onProjectileSpawned = null)
            {
                if (!SucceedActivation)
                {
                    return false;
                }

                ActivatedPowers.Add(power);
                if (ProjectileFactory != null && onProjectileSpawned != null)
                {
                    for (int i = 0; i < SimulatedBarrierCount; i++)
                    {
                        ProjectileController proj = ProjectileFactory();
                        if (proj != null)
                        {
                            proj.power = power;
                            onProjectileSpawned(proj);
                            ConfiguredProjectiles.Add(proj);
                        }
                    }
                }

                return true;
            }
        }

        private sealed class RecordingFXManager : FXManager
        {
            public readonly List<string> PlayedFxNames = new List<string>();
            public readonly List<string> CreatedParticles = new List<string>();
            public int ClearCount;

            public override GameObject PlayFX(
                string prefabName,
                Vector3 worldPos,
                bool attach = false,
                Transform parent = null,
                Vector3? localOffset = null,
                bool inheritFacingX = true,
                bool matchRotation = false,
                Transform facingRef = null)
            {
                PlayedFxNames.Add(prefabName);
                return null;
            }

            public override GameObject CreateParticle(
                string name,
                Transform node = null,
                bool attach = false,
                Vector3? localOffset = null,
                bool inheritFacingX = true,
                bool matchRotation = false,
                Transform facingRef = null)
            {
                CreatedParticles.Add(name);
                return null;
            }

            public override void Clear()
            {
                ClearCount++;
            }
        }

        private sealed class TestBibleCastDataProvider : IBibleCastDataProvider
        {
            private readonly Func<int, int> levelGetter;
            private readonly Func<int, int, Magic> magicGetter;
            private readonly IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities;

            public TestBibleCastDataProvider(
                Func<int, int> levelGetter,
                Func<int, int, Magic> magicGetter,
                IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> abilities)
            {
                this.levelGetter = levelGetter;
                this.magicGetter = magicGetter;
                this.abilities = abilities;
            }

            public int GetBibleLevel(int magicId)
            {
                return levelGetter != null ? levelGetter(magicId) : 1;
            }

            public bool TryGetMagic(int magicId, int level, out Magic magic)
            {
                magic = magicGetter != null ? magicGetter(magicId, level) : null;
                return magic != null;
            }

            public IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> GetBibleAbilities()
            {
                return abilities;
            }
        }

        private sealed class CastHarness
        {
            public DataBase DataBase;
            public EffectManager EffectManager;
            public Parser Parser;
            public StatsManager StatsManager;
            public RecordingPlayerCombat Combat;
            public RecordingOrbitProjectile Orbit;
            public RecordingFXManager FxManager;
            public PlayerController Controller;
            public GameObject CastingBar;
            public GameObject[] MagicIcons;
            public Image[] MagicIconImages;
            public readonly List<int> SucceededMagicIds = new List<int>();
        }

        private CastHarness CreateCastHarness(
            int maxHp = 200,
            int currentHp = 100,
            int maxSp = 200,
            int currentSp = 150,
            int mp = 100,
            int atk = 80,
            int def = 40,
            Dictionary<(int, int), Magic> customMagics = null,
            Dictionary<(int, int), BibleAbilityDefinition> customAbilities = null)
        {
            var harness = new CastHarness();

            GameObject dbGo = Track(new GameObject("TestDataBase"));
            harness.DataBase = dbGo.AddComponent<DataBase>();
            harness.EffectManager = dbGo.AddComponent<EffectManager>();
            harness.DataBase.effectManager = harness.EffectManager;
            harness.DataBase.EquipBibleClear();
            harness.DataBase.playerStats = new Stats
            {
                id = 1,
                level = 10,
                maxHp = maxHp,
                currentHp = currentHp,
                maxSp = maxSp,
                currentSp = currentSp,
                mp = mp,
                atk = atk,
                def = def
            };

            GameObject parserGo = Track(new GameObject("TestParser"));
            parserGo.SetActive(false);
            harness.Parser = parserGo.AddComponent<Parser>();
            harness.Parser.itemDict = projectItems;
            harness.Parser.magicsDict = customMagics ?? CloneMagicDict(projectMagics);
            harness.Parser.bibleAbilitiesDict = customAbilities ?? new Dictionary<(int, int), BibleAbilityDefinition>();

            // StatsManager.Awake가 싱글턴 Parser/DataBase에 접근하지 않도록 비활성 상태에서 부착
            GameObject statsGo = Track(new GameObject("TestPlayerStats"));
            statsGo.SetActive(false);
            harness.StatsManager = statsGo.AddComponent<StatsManager>();
            harness.StatsManager.isPlayer = true;
            harness.StatsManager.stats = new Stats
            {
                id = 1,
                level = 10,
                maxHp = maxHp,
                currentHp = currentHp,
                maxSp = maxSp,
                currentSp = currentSp,
                mp = mp,
                atk = atk,
                def = def
            };
            harness.DataBase.statsManager = harness.StatsManager;

            GameObject playerGo = Track(new GameObject("TestPlayerController"));
            harness.Controller = playerGo.AddComponent<PlayerController>();
            harness.Combat = playerGo.AddComponent<RecordingPlayerCombat>();
            harness.Orbit = playerGo.AddComponent<RecordingOrbitProjectile>();
            harness.FxManager = playerGo.AddComponent<RecordingFXManager>();
            harness.Controller.dir = 1f;
            harness.Controller.holylayPrefabName = "HolyRay_Test";

            harness.CastingBar = Track(new GameObject("TestCastingBar"));
            harness.MagicIcons = new GameObject[4];
            harness.MagicIconImages = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject iconGo = Track(new GameObject("TestMagicIcon_" + i));
                harness.MagicIcons[i] = iconGo;
                harness.MagicIconImages[i] = iconGo.AddComponent<Image>();
            }

            harness.Controller.BindBibleCastComponents(
                stats: harness.StatsManager,
                playerCombat: harness.Combat,
                fx: harness.FxManager,
                orbitProjectile: harness.Orbit,
                castingBarObject: harness.CastingBar,
                iconObjects: harness.MagicIcons);

            harness.Controller.SetBibleCastOverrides(
                dataProvider: null,
                dataBaseOverride: harness.DataBase,
                parserOverride: harness.Parser,
                powerModifier: null);

            harness.Controller.OnMagicCastSucceeded += id => harness.SucceededMagicIds.Add(id);

            return harness;
        }

        private ProjectileController CreateTestProjectile(string name = "TestProjectile")
        {
            GameObject go = Track(new GameObject(name));
            go.AddComponent<Rigidbody2D>();
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.5f, 3.0f);
            box.offset = new Vector2(0.1f, 0.2f);
            ProjectileController proj = go.AddComponent<ProjectileController>();
            proj.damageMultiplier = 1f;
            proj.CaptureInitialDefaults(force: true);
            return proj;
        }

        private static Dictionary<(int, int), Magic> CloneMagicDict(IReadOnlyDictionary<(int, int), Magic> source)
        {
            var copy = new Dictionary<(int, int), Magic>(source.Count);
            foreach (KeyValuePair<(int, int), Magic> kv in source)
            {
                Magic m = kv.Value;
                copy[kv.Key] = new Magic
                {
                    magicId = m.magicId,
                    magicName = m.magicName,
                    magicType = m.magicType,
                    level = m.level,
                    cost = m.cost,
                    damageRatio = m.damageRatio,
                    atkRatio = m.atkRatio,
                    defRatio = m.defRatio,
                    hpRecovery = m.hpRecovery,
                    spRecovery = m.spRecovery,
                    duration = m.duration,
                    tick = m.tick
                };
            }

            return copy;
        }

        private static Magic CreateFixedPowerHolyRayMagic(int level, int cost = 30)
        {
            return new Magic
            {
                magicId = 25,
                magicName = "holyray",
                magicType = EMagicType.holyray,
                level = level,
                cost = cost,
                damageRatio = 1.0f
            };
        }

        #endregion

        #region 1. Resolver & Milestones (Pure Logic)

        [Test]
        public void Resolve_ClampsLevelsBelow1AndAbove10()
        {
            var abilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, BibleAbilityEffectKey.RayCleanse, 1f, "BIBLE_25_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };

            BibleAbilityResolution low = BibleAbilityResolver.Resolve(25, -3, abilities);
            Assert.AreEqual(1, low.Level);
            Assert.AreEqual(0, low.ActiveCount);
            Assert.AreEqual(5, low.NextUnlockLevel);

            BibleAbilityResolution zero = BibleAbilityResolver.Resolve(25, 0, abilities);
            Assert.AreEqual(1, zero.Level);
            Assert.AreEqual(0, zero.ActiveCount);
            Assert.AreEqual(5, zero.NextUnlockLevel);

            BibleAbilityResolution high = BibleAbilityResolver.Resolve(25, 15, abilities);
            Assert.AreEqual(10, high.Level);
            Assert.AreEqual(2, high.ActiveCount);
            Assert.IsNull(high.NextUnlockLevel);
        }

        [Test]
        public void Resolve_DifferentKeys_MatchesUnlockTableAcrossLevels1To10()
        {
            var abilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, BibleAbilityEffectKey.RayCleanse, 1f, "BIBLE_25_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };

            int[] levels = { 1, 4, 5, 6, 9, 10 };
            int[] expectedCounts = { 0, 0, 1, 1, 1, 2 };
            int?[] expectedNextUnlocks = { 5, 5, 10, 10, 10, null };

            for (int i = 0; i < levels.Length; i++)
            {
                BibleAbilityResolution res = BibleAbilityResolver.Resolve(25, levels[i], abilities);
                Assert.AreEqual(expectedCounts[i], res.ActiveCount, $"Level {levels[i]} ActiveCount mismatch");
                Assert.AreEqual(expectedNextUnlocks[i], res.NextUnlockLevel, $"Level {levels[i]} NextUnlockLevel mismatch");
            }

            BibleAbilityResolution lv10 = BibleAbilityResolver.Resolve(25, 10, abilities);
            Assert.IsTrue(lv10.TryGetValue(BibleAbilityEffectKey.RayCleanse, out float cleanse));
            Assert.AreEqual(1f, cleanse, 1e-6f);
            Assert.IsTrue(lv10.TryGetValue(BibleAbilityEffectKey.RayWidthScale, out float width));
            Assert.AreEqual(1.25f, width, 1e-6f);
        }

        [Test]
        public void Resolve_SameEffectKey_ReplacesWithHigherStageValueWithoutSummingOrDoubleEntry()
        {
            var abilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (26, 5), new BibleAbilityDefinition(26, 5, BibleAbilityEffectKey.InstantHealRatio, 0.10f, "BIBLE_26_L5") },
                { (26, 10), new BibleAbilityDefinition(26, 10, BibleAbilityEffectKey.InstantHealRatio, 0.15f, "BIBLE_26_L10") },
            };

            BibleAbilityResolution lv4 = BibleAbilityResolver.Resolve(26, 4, abilities);
            Assert.AreEqual(0, lv4.ActiveCount);
            Assert.IsFalse(lv4.TryGetValue(BibleAbilityEffectKey.InstantHealRatio, out _));

            BibleAbilityResolution lv5 = BibleAbilityResolver.Resolve(26, 5, abilities);
            Assert.AreEqual(1, lv5.ActiveCount);
            Assert.IsTrue(lv5.TryGetValue(BibleAbilityEffectKey.InstantHealRatio, out float val5));
            Assert.AreEqual(0.10f, val5, 1e-6f);

            BibleAbilityResolution lv9 = BibleAbilityResolver.Resolve(26, 9, abilities);
            Assert.AreEqual(1, lv9.ActiveCount);
            Assert.IsTrue(lv9.TryGetValue(BibleAbilityEffectKey.InstantHealRatio, out float val9));
            Assert.AreEqual(0.10f, val9, 1e-6f);

            BibleAbilityResolution lv10 = BibleAbilityResolver.Resolve(26, 10, abilities);
            Assert.AreEqual(1, lv10.ActiveCount, "동일 키 대체 시 Lv.10 활성 개수는 1이어야 한다.");
            Assert.AreEqual(1, lv10.ActiveAbilities.Count);
            Assert.AreEqual(10, lv10.ActiveAbilities[0].UnlockLevel, "Lv.5 항목이 잔존하거나 먼저 실행되어서는 안 된다.");
            Assert.IsTrue(lv10.TryGetValue(BibleAbilityEffectKey.InstantHealRatio, out float val10));
            Assert.AreEqual(0.15f, val10, 1e-6f, "0.10 + 0.15 = 0.25가 아니라 상위 단계 0.15로 대체되어야 한다.");
            Assert.IsNull(lv10.NextUnlockLevel);
        }

        [Test]
        public void Resolve_UnregisteredStages_AreSkipped()
        {
            var empty = new Dictionary<(int, int), BibleAbilityDefinition>();
            BibleAbilityResolution emptyLv1 = BibleAbilityResolver.Resolve(25, 1, empty);
            Assert.AreEqual(0, emptyLv1.ActiveCount);
            Assert.IsNull(emptyLv1.NextUnlockLevel);
            Assert.AreEqual(0, BibleAbilityResolver.GetMilestones(25, 1, empty).Count);

            var onlyLv10 = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };
            BibleAbilityResolution onlyLv10At4 = BibleAbilityResolver.Resolve(25, 4, onlyLv10);
            Assert.AreEqual(0, onlyLv10At4.ActiveCount);
            Assert.AreEqual(10, onlyLv10At4.NextUnlockLevel);

            BibleAbilityResolution onlyLv10At5 = BibleAbilityResolver.Resolve(25, 5, onlyLv10);
            Assert.AreEqual(0, onlyLv10At5.ActiveCount);
            Assert.AreEqual(10, onlyLv10At5.NextUnlockLevel);

            BibleAbilityResolution onlyLv10At10 = BibleAbilityResolver.Resolve(25, 10, onlyLv10);
            Assert.AreEqual(1, onlyLv10At10.ActiveCount);
            Assert.IsNull(onlyLv10At10.NextUnlockLevel);

            var onlyLv5 = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, BibleAbilityEffectKey.RayCleanse, 1f, "BIBLE_25_L5") },
            };
            BibleAbilityResolution onlyLv5At5 = BibleAbilityResolver.Resolve(25, 5, onlyLv5);
            Assert.AreEqual(1, onlyLv5At5.ActiveCount);
            Assert.IsNull(onlyLv5At5.NextUnlockLevel);
        }

        [Test]
        public void GetMilestones_ReturnsLockedActiveSupersededStates_AndHidesUnregisteredRows()
        {
            var distinct = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, BibleAbilityEffectKey.RayCleanse, 1f, "BIBLE_25_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };

            IReadOnlyList<BibleAbilityMilestone> m4 = BibleAbilityResolver.GetMilestones(25, 4, distinct);
            Assert.AreEqual(2, m4.Count);
            Assert.AreEqual(BibleAbilityMilestoneState.Locked, m4[0].State);
            Assert.AreEqual(BibleAbilityMilestoneState.Locked, m4[1].State);

            IReadOnlyList<BibleAbilityMilestone> m5 = BibleAbilityResolver.GetMilestones(25, 5, distinct);
            Assert.AreEqual(2, m5.Count);
            Assert.AreEqual(BibleAbilityMilestoneState.Active, m5[0].State);
            Assert.AreEqual(BibleAbilityMilestoneState.Locked, m5[1].State);

            IReadOnlyList<BibleAbilityMilestone> m10 = BibleAbilityResolver.GetMilestones(25, 10, distinct);
            Assert.AreEqual(2, m10.Count);
            Assert.AreEqual(BibleAbilityMilestoneState.Active, m10[0].State);
            Assert.AreEqual(BibleAbilityMilestoneState.Active, m10[1].State);

            var sameKey = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (26, 5), new BibleAbilityDefinition(26, 5, BibleAbilityEffectKey.InstantHealRatio, 0.10f, "BIBLE_26_L5") },
                { (26, 10), new BibleAbilityDefinition(26, 10, BibleAbilityEffectKey.InstantHealRatio, 0.15f, "BIBLE_26_L10") },
            };

            IReadOnlyList<BibleAbilityMilestone> healLv5 = BibleAbilityResolver.GetMilestones(26, 5, sameKey);
            Assert.AreEqual(2, healLv5.Count);
            Assert.AreEqual(BibleAbilityMilestoneState.Active, healLv5[0].State);
            Assert.AreEqual(BibleAbilityMilestoneState.Locked, healLv5[1].State);

            IReadOnlyList<BibleAbilityMilestone> healLv10 = BibleAbilityResolver.GetMilestones(26, 10, sameKey);
            Assert.AreEqual(2, healLv10.Count);
            Assert.AreEqual(BibleAbilityMilestoneState.Superseded, healLv10[0].State);
            Assert.AreEqual(BibleAbilityMilestoneState.Active, healLv10[1].State);

            // 미등록 행은 숨김
            var singleRow = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };
            IReadOnlyList<BibleAbilityMilestone> hiddenLv5 = BibleAbilityResolver.GetMilestones(25, 4, singleRow);
            Assert.AreEqual(1, hiddenLv5.Count);
            Assert.AreEqual(10, hiddenLv5[0].UnlockLevel);
            Assert.AreEqual(BibleAbilityMilestoneState.Locked, hiddenLv5[0].State);
        }

        [Test]
        public void TryBuildBibleCastContext_DoesNotMutateSharedMagicInstance()
        {
            CastHarness harness = CreateCastHarness();
            harness.DataBase.SetBibleLevel(25, 10);

            Magic sharedMagic = harness.Parser.magicsDict[(25, 10)];
            float originalDamageRatio = sharedMagic.damageRatio;
            int originalCost = sharedMagic.cost;
            float originalDuration = sharedMagic.duration;

            Assert.IsTrue(harness.Controller.TryBuildBibleCastContext(25, out BibleCastContext context));
            Assert.AreEqual(25, context.MagicId);
            Assert.AreEqual(10, context.Level);
            Assert.AreEqual(originalDamageRatio, context.DamageRatio, 1e-6f);
            Assert.AreEqual(originalCost, context.Cost);
            Assert.AreEqual(originalDuration, context.Duration, 1e-6f);

            // 공유 Magic 인스턴스 필드 불변 확인
            Assert.AreEqual(originalDamageRatio, sharedMagic.damageRatio, 1e-6f);
            Assert.AreEqual(originalCost, sharedMagic.cost);
            Assert.AreEqual(originalDuration, sharedMagic.duration, 1e-6f);
        }

        #endregion

        #region 2. SPEC 01B Section 3 Verification (Test-Only Provider & Same/Different Keys)

        [Test]
        public void MagicCast_Id25_TestProviderSameKeyMultipliers_Applies100_120_120_150AcrossLv4_5_9_10()
        {
            CastHarness harness = CreateCastHarness(maxSp: 500, currentSp: 500, mp: 100);
            harness.Combat.ProjectileFactory = () => CreateTestProjectile("HolyRaySameKey");

            // 테스트 전용 데이터 공급자로만 ID 25에 Lv.5 배수 1.2, Lv.10 동일 키 배수 1.5 주입
            // 실제 Magic.csv의 레벨별 성장분과 분리하기 위해 고정 기본 위력 100(damageRatio = 1.0, mp = 100) 사용
            var testAbilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, TestPowerMultiplierKey, 1.2f, "TEST_POWER_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, TestPowerMultiplierKey, 1.5f, "TEST_POWER_L10") },
            };

            var testProvider = new TestBibleCastDataProvider(
                levelGetter: id => harness.DataBase.GetBibleLevel(id),
                magicGetter: (id, level) => id == 25 ? CreateFixedPowerHolyRayMagic(level, cost: 30) : null,
                abilities: testAbilities);

            int modifierInvocationCount = 0;
            Func<BibleCastContext, int, int> testOnlyPowerModifier = (ctx, basePower) =>
            {
                modifierInvocationCount++;
                if (ctx.TryGetValue(TestPowerMultiplierKey, out float scale))
                {
                    return Mathf.RoundToInt(basePower * scale);
                }

                return basePower;
            };

            harness.Controller.SetBibleCastOverrides(
                dataProvider: testProvider,
                dataBaseOverride: harness.DataBase,
                parserOverride: harness.Parser,
                powerModifier: testOnlyPowerModifier);

            // Lv.1로 장착 상태를 고정해 두고 이후 강화 시 재장착 없이 다음 시전에 반영되는지도 함께 확인
            harness.DataBase.equippedBible[0] = projectItems[25];
            harness.DataBase.currentMagic[0] = CreateFixedPowerHolyRayMagic(1, cost: 30);

            int[] testLevels = { 4, 5, 9, 10 };
            int[] expectedDamages = { 100, 120, 120, 150 };

            for (int i = 0; i < testLevels.Length; i++)
            {
                int level = testLevels[i];
                harness.DataBase.SetBibleLevel(25, level);
                int spBefore = harness.StatsManager.stats.currentSp;
                int modCountBefore = modifierInvocationCount;

                harness.Controller.MagicCast(25);

                Assert.AreEqual(i + 1, harness.Combat.SingleAttacks.Count, $"Lv.{level} 시전 기록 누락");
                Assert.AreEqual(expectedDamages[i], harness.Combat.SingleAttacks[i].Damage, $"Lv.{level} 기본 공격력 불일치");
                Assert.AreEqual(modCountBefore + 1, modifierInvocationCount, $"Lv.{level}에서 추가 능력 평가는 정확히 1회여야 한다.");
                Assert.AreEqual(spBefore - 30, harness.StatsManager.stats.currentSp, $"Lv.{level} SP 차감 불일치");
                Assert.AreEqual(i + 1, harness.SucceededMagicIds.Count);
            }

            // Lv.10에서 Lv.5와 중복 없이 상위 1개 키만 전달되었는지 투사체 복사 상태도 확인
            ProjectileController lv10Proj = harness.Combat.ConfiguredProjectiles[3];
            Assert.AreEqual(10, lv10Proj.BibleState.BibleLevel);
            Assert.AreEqual(1, lv10Proj.BibleState.ActiveEffectCount);
            Assert.IsTrue(lv10Proj.BibleState.TryGetValue(TestPowerMultiplierKey, out float lv10Scale));
            Assert.AreEqual(1.5f, lv10Scale, 1e-6f);
        }

        [Test]
        public void MagicCast_Id25_DifferentKeyAtLv10_DeliversBothKeysToActualCast()
        {
            CastHarness harness = CreateCastHarness(maxSp: 300, currentSp: 300, mp: 100);
            harness.Combat.ProjectileFactory = () => CreateTestProjectile("HolyRayTwoKeys");

            var testAbilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, TestPowerMultiplierKey, 1.2f, "TEST_POWER_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };

            var testProvider = new TestBibleCastDataProvider(
                levelGetter: id => harness.DataBase.GetBibleLevel(id),
                magicGetter: (id, level) => id == 25 ? CreateFixedPowerHolyRayMagic(level, cost: 30) : null,
                abilities: testAbilities);

            harness.Controller.SetBibleCastOverrides(
                dataProvider: testProvider,
                dataBaseOverride: harness.DataBase,
                parserOverride: harness.Parser,
                powerModifier: (ctx, basePower) =>
                    ctx.TryGetValue(TestPowerMultiplierKey, out float scale)
                        ? Mathf.RoundToInt(basePower * scale)
                        : basePower);

            harness.DataBase.SetBibleLevel(25, 10);
            harness.Controller.MagicCast(25);

            Assert.AreEqual(1, harness.Combat.SingleAttacks.Count);
            Assert.AreEqual(120, harness.Combat.SingleAttacks[0].Damage);
            Assert.AreEqual(1, harness.Combat.ConfiguredProjectiles.Count);

            BibleProjectileRuntimeState state = harness.Combat.ConfiguredProjectiles[0].BibleState;
            Assert.IsTrue(state.IsConfigured);
            Assert.AreEqual(25, state.MagicId);
            Assert.AreEqual(10, state.BibleLevel);
            Assert.AreEqual(2, state.ActiveEffectCount, "서로 다른 두 키가 모두 전달되어야 한다.");
            Assert.IsTrue(state.TryGetValue(TestPowerMultiplierKey, out float powerScale));
            Assert.AreEqual(1.2f, powerScale, 1e-6f);
            Assert.IsTrue(state.TryGetValue(BibleAbilityEffectKey.RayWidthScale, out float widthScale));
            Assert.AreEqual(1.25f, widthScale, 1e-6f);
        }

        #endregion

        #region 3. Empty Deployment Table Regression & Existing 6 Bibles Parity

        [Test]
        public void MagicCast_EmptyInjectedAbilityTable_PreservesBasePowerAndSingleCostPerSuccessfulCast()
        {
            CastHarness harness = CreateCastHarness(
                maxHp: 200,
                currentHp: 100,
                maxSp: 400,
                currentSp: 400,
                mp: 100,
                atk: 80,
                def: 40,
                customMagics: CloneMagicDict(projectMagics),
                customAbilities: new Dictionary<(int, int), BibleAbilityDefinition>());

            harness.Combat.ProjectileFactory = () => CreateTestProjectile("EmptyTableProj");
            harness.Orbit.ProjectileFactory = () => CreateTestProjectile("EmptyTableOrbit");

            // 25: holyray Lv.1 (cost 30, damageRatio 0.5 -> 50)
            harness.DataBase.SetBibleLevel(25, 1);
            int spBefore = harness.StatsManager.stats.currentSp;
            harness.Controller.MagicCast(25);
            Assert.AreEqual(50, harness.Combat.SingleAttacks[0].Damage);
            Assert.AreEqual(spBefore - 30, harness.StatsManager.stats.currentSp);
            Assert.AreEqual(0, harness.Combat.ConfiguredProjectiles[0].BibleState.ActiveEffectCount);

            // 26: heal Lv.5 (cost 56, hpRecovery 30%, tick 1.0s)
            harness.DataBase.SetBibleLevel(26, 5);
            spBefore = harness.StatsManager.stats.currentSp;
            harness.Controller.MagicCast(26);
            Assert.AreEqual(spBefore - projectMagics[(26, 5)].cost, harness.StatsManager.stats.currentSp);
            Assert.IsTrue(harness.EffectManager.HasEffect(EffectType.Heal));

            // 27: megido Lv.10 (cost 95, damageRatio 1.5 -> 150, 2발 발사지만 SP는 1회만 차감)
            harness.DataBase.SetBibleLevel(27, 10);
            spBefore = harness.StatsManager.stats.currentSp;
            harness.Controller.MagicCast(27);
            Assert.AreEqual(2, harness.Combat.RangeAttacks.Count);
            Assert.AreEqual(150, harness.Combat.RangeAttacks[0].Damage);
            Assert.AreEqual(150, harness.Combat.RangeAttacks[1].Damage);
            Assert.AreEqual(spBefore - projectMagics[(27, 10)].cost, harness.StatsManager.stats.currentSp);

            // 28: barrier Lv.10 (cost 114, damageRatio 1.0 -> 100, 4개 방패 생성이지만 SP는 1회만 차감)
            harness.DataBase.SetBibleLevel(28, 10);
            spBefore = harness.StatsManager.stats.currentSp;
            harness.Controller.MagicCast(28);
            Assert.AreEqual(1, harness.Orbit.ActivatedPowers.Count);
            Assert.AreEqual(100, harness.Orbit.ActivatedPowers[0]);
            Assert.AreEqual(4, harness.Orbit.ConfiguredProjectiles.Count);
            Assert.AreEqual(spBefore - projectMagics[(28, 10)].cost, harness.StatsManager.stats.currentSp);

            // No preview in this fixture. A failed cast must not spend SP or spawn legacy bullets.
            harness.DataBase.SetBibleLevel(29, 5);
            spBefore = harness.StatsManager.stats.currentSp;
            Assert.IsFalse(harness.Controller.TryMagicCast(29));
            Assert.AreEqual(2, harness.Combat.RangeAttacks.Count);
            Assert.AreEqual(spBefore, harness.StatsManager.stats.currentSp);

            // 30: enhance Lv.10 (cost 38, atkRatio 1.0 -> +80, defRatio 1.0 -> -40)
            harness.DataBase.SetBibleLevel(30, 10);
            spBefore = harness.StatsManager.stats.currentSp;
            harness.Controller.MagicCast(30);
            Assert.AreEqual(spBefore - projectMagics[(30, 10)].cost, harness.StatsManager.stats.currentSp);
            Assert.IsTrue(harness.EffectManager.HasEffect(EffectType.RiskBoost));
            Assert.AreEqual(160, harness.DataBase.playerStats.atk);
            Assert.AreEqual(0, harness.DataBase.playerStats.def);

            // 성공한 시전마다 정확히 1회씩 이벤트 발행
            CollectionAssert.AreEqual(new[] { 25, 26, 27, 28, 30 }, harness.SucceededMagicIds);
        }

        #endregion

        #region 4. Failure Handling, Duplicate Prevention, SP Boundaries & Tutorial Exception

        [Test]
        public void Grace_CancelInterruptedDuplicateAndCostBoundary()
        {
            var h=CreateCastHarness(maxSp:200,currentSp:200);
            h.Controller.gameObject.AddComponent<BoxCollider2D>();
            var runtime=h.Controller.gameObject.AddComponent<BibleRuntime>();
            // EditMode does not run Awake automatically.
            typeof(BibleRuntime).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(runtime,null);
            int cost=projectMagics[(33,1)].cost;
            Assert.IsFalse(h.Controller.TryMagicCast(33));
            var first=runtime.Enter(33);
            runtime.Cancel();
            runtime.Exit(33,first,true);
            var second=runtime.Enter(33);
            runtime.Exit(33,second,false);
            Assert.IsFalse(runtime.GraceActive);
            Assert.AreEqual(200,h.StatsManager.stats.currentSp);
            Assert.AreEqual(0,h.SucceededMagicIds.Count);
            int third=runtime.Enter(33);
            runtime.Exit(33,second,true);
            runtime.Exit(33,third,true);
            runtime.Exit(33,third,true);
            Assert.IsTrue(runtime.GraceActive);
            Assert.AreEqual(200-cost,h.StatsManager.stats.currentSp);
            Assert.AreEqual(1,h.SucceededMagicIds.Count);
            runtime.Reveal("casting");
            h.StatsManager.stats.currentSp=h.DataBase.playerStats.currentSp=cost;
            runtime.Exit(33,runtime.Enter(33),true);
            Assert.IsFalse(runtime.GraceActive);
            Assert.AreEqual(cost,h.DataBase.playerStats.currentSp);
            Assert.AreEqual(1,h.SucceededMagicIds.Count);
        }

        [Test]
        public void MagicCast_InvalidIdsAndUnhandledMagicTypes_FailWithZeroSpFxOrSuccess()
        {
            Dictionary<(int, int), Magic> magics = CloneMagicDict(projectMagics);
            // 미지원 타입과 잘못된 ID의 shield를 테스트 사전에 임시 주입
            magics[(901, 1)] = new Magic { magicId = 901, magicName = "none_test", magicType = EMagicType.none, level = 1, cost = 10 };
            magics[(902, 1)] = new Magic { magicId = 902, magicName = "shield_test", magicType = EMagicType.shield, level = 1, cost = 50 };
            magics[(903, 1)] = new Magic { magicId = 903, magicName = "transform_test", magicType = EMagicType.transform, level = 1, cost = 50 };

            CastHarness harness = CreateCastHarness(maxSp: 200, currentSp: 200, customMagics: magics);

            int[] invalidOrUnhandledIds = { -1, 0, 34, 32, 999, 901, 902, 903 };
            foreach (int id in invalidOrUnhandledIds)
            {
                Assert.IsFalse(harness.Controller.TryMagicCast(id), $"ID {id}는 실패해야 한다.");
            }

            Assert.AreEqual(200, harness.StatsManager.stats.currentSp);
            Assert.AreEqual(200, harness.DataBase.playerStats.currentSp);
            Assert.AreEqual(0, harness.FxManager.PlayedFxNames.Count);
            Assert.AreEqual(0, harness.SucceededMagicIds.Count);
            Assert.AreEqual(0, harness.Combat.SingleAttacks.Count);
            Assert.AreEqual(0, harness.Combat.RangeAttacks.Count);
        }

        [Test]
        public void MagicCast_DuplicateHealAndEnhance_AreBlockedInIconDisplayAndExecution()
        {
            CastHarness harness = CreateCastHarness(maxHp: 200, currentHp: 50, maxSp: 300, currentSp: 300, atk: 80, def: 40);
            harness.DataBase.SetBibleLevel(26, 5);
            harness.DataBase.SetBibleLevel(30, 5);

            harness.DataBase.equippedBible[0] = projectItems[26];
            harness.DataBase.currentMagic[0] = harness.Parser.magicsDict[(26, 5)];
            harness.DataBase.equippedBible[1] = projectItems[30];
            harness.DataBase.currentMagic[1] = harness.Parser.magicsDict[(30, 5)];

            // 시전 전 아이콘 표시: 둘 다 사용 가능
            harness.Controller.CastingBarSwitch(true);
            Assert.IsTrue(harness.Controller.castable[0]);
            Assert.IsTrue(harness.Controller.castable[1]);
            Assert.AreEqual((Color)new Color32(255, 255, 255, 255), harness.MagicIconImages[0].color);
            Assert.AreEqual((Color)new Color32(255, 255, 255, 255), harness.MagicIconImages[1].color);

            // 1차 치유·희생 시전 성공
            Assert.IsTrue(harness.Controller.TryMagicCast(26));
            Assert.IsTrue(harness.Controller.TryMagicCast(30));
            Assert.AreEqual(216, harness.StatsManager.stats.currentSp); // 300 - 56 - 28
            Assert.AreEqual(2, harness.SucceededMagicIds.Count);
            int fxAfterFirstCasts = harness.FxManager.PlayedFxNames.Count;
            int particlesAfterFirstCasts = harness.FxManager.CreatedParticles.Count;
            int atkAfterEnhance = harness.DataBase.playerStats.atk;
            int defAfterEnhance = harness.DataBase.playerStats.def;
            Assert.AreEqual(2, harness.EffectManager.ActiveEffectCount);

            // 활성 중 아이콘 표시: 중복 방지로 둘 다 사용 불가(어둡게) 표시
            harness.Controller.CastingBarSwitch(true);
            Assert.IsFalse(harness.Controller.castable[0], "치유 유지 중에는 아이콘 단계에서 사용 불가여야 한다.");
            Assert.IsFalse(harness.Controller.castable[1], "희생 유지 중에는 아이콘 단계에서 사용 불가여야 한다.");
            Assert.AreEqual((Color)new Color32(125, 125, 125, 255), harness.MagicIconImages[0].color);
            Assert.AreEqual((Color)new Color32(125, 125, 125, 255), harness.MagicIconImages[1].color);

            // 활성 중 재시전 시도: 실패 처리 (SP·FX·성공 이벤트·스탯·효과 개수 모두 불변)
            Assert.IsFalse(harness.Controller.TryMagicCast(26), "치유 유지 중 중복 시전은 실패해야 한다.");
            Assert.IsFalse(harness.Controller.TryMagicCast(30), "희생 유지 중 중복 시전은 실패해야 한다.");
            Assert.AreEqual(216, harness.StatsManager.stats.currentSp);
            Assert.AreEqual(216, harness.DataBase.playerStats.currentSp);
            Assert.AreEqual(fxAfterFirstCasts, harness.FxManager.PlayedFxNames.Count, "실패 시 성공 FX가 재생되면 안 된다.");
            Assert.AreEqual(particlesAfterFirstCasts, harness.FxManager.CreatedParticles.Count);
            Assert.AreEqual(2, harness.SucceededMagicIds.Count, "실패 시 OnMagicCastSucceeded가 발행되면 안 된다.");
            Assert.AreEqual(2, harness.EffectManager.ActiveEffectCount);
            Assert.AreEqual(atkAfterEnhance, harness.DataBase.playerStats.atk);
            Assert.AreEqual(defAfterEnhance, harness.DataBase.playerStats.def);

            // 효과 만료 후에는 아이콘·시전 모두 다시 허용된다.
            harness.EffectManager.AdvanceEffects(15f);
            Assert.IsFalse(harness.EffectManager.HasEffect(EffectType.Heal));
            Assert.IsFalse(harness.EffectManager.HasEffect(EffectType.RiskBoost));
            Assert.AreEqual(80, harness.DataBase.playerStats.atk);
            Assert.AreEqual(40, harness.DataBase.playerStats.def);

            harness.Controller.CastingBarSwitch(true);
            Assert.IsTrue(harness.Controller.castable[0]);
            Assert.IsTrue(harness.Controller.castable[1]);
            Assert.IsTrue(harness.Controller.TryMagicCast(26));
            Assert.IsTrue(harness.Controller.TryMagicCast(30));
            Assert.AreEqual(4, harness.SucceededMagicIds.Count);
        }

        [Test]
        public void MagicCast_SpBoundaryAndTutorialException_PreserveStrictGreaterRuleAndMinSp1()
        {
            // ID 25 holyray cost = 30
            CastHarness harness = CreateCastHarness(maxSp: 100, currentSp: 30, mp: 100);
            harness.DataBase.equippedBible[0] = projectItems[25];
            harness.DataBase.currentMagic[0] = harness.Parser.magicsDict[(25, 1)];

            // 일반 시전: SP == 비용(30)은 사용 불가
            harness.Controller.CastingBarSwitch(true);
            Assert.IsFalse(harness.Controller.castable[0]);
            Assert.IsFalse(harness.Controller.TryMagicCast(25));
            Assert.AreEqual(30, harness.StatsManager.stats.currentSp);
            Assert.AreEqual(0, harness.SucceededMagicIds.Count);
            Assert.AreEqual(0, harness.Combat.SingleAttacks.Count);

            // 일반 시전: SP == 비용 + 1(31)은 사용 가능, 시전 후 SP == 1
            harness.DataBase.playerStats.currentSp = 31;
            harness.StatsManager.stats.currentSp = 31;
            harness.Controller.CastingBarSwitch(true);
            Assert.IsTrue(harness.Controller.castable[0]);
            Assert.IsTrue(harness.Controller.TryMagicCast(25));
            Assert.AreEqual(1, harness.StatsManager.stats.currentSp);
            Assert.AreEqual(1, harness.DataBase.playerStats.currentSp);
            Assert.AreEqual(1, harness.SucceededMagicIds.Count);

            // 튜토리얼 예외: SP가 비용 이하(10)여도 사용 가능하고 최소 SP 1 유지
            harness.DataBase.playerStats.currentSp = 10;
            harness.StatsManager.stats.currentSp = 10;
            harness.Controller.tutorialIgnoreSpCost = true;
            harness.Controller.CastingBarSwitch(true);
            Assert.IsTrue(harness.Controller.castable[0]);
            Assert.IsTrue(harness.Controller.TryMagicCast(25));
            Assert.AreEqual(1, harness.StatsManager.stats.currentSp);
            Assert.AreEqual(2, harness.SucceededMagicIds.Count);
        }

        #endregion

        #region Milestones using the deployed table

        private CastHarness MilestoneHarness(int level)
        {
            var h = CreateCastHarness(maxHp: 110, currentHp: 10, maxSp: 1000, currentSp: 1000);
            var data = h.Parser.LoadBibleAbilitiesFromResources();
            Assert.IsFalse(data.HasErrors);
            foreach (int id in new[] { 25, 26, 27, 28, 30 })
                h.DataBase.SetBibleLevel(id, level);
            h.Combat.ProjectileFactory = h.Orbit.ProjectileFactory = () =>
            {
                var p = CreateTestProjectile();
                p.fromPlayer = true;
                p.lifeTime = 3f;
                return p;
            };
            return h;
        }

        [TestCase(4, 1f, 0, 100)]
        [TestCase(5, 1.25f, 6, 150)]
        [TestCase(9, 1.25f, 6, 150)]
        [TestCase(10, 1.5f, 11, 200)]
        public void Milestones_RayPrayerAndSacrifice(int level, float width, int instant, int mp)
        {
            var h = MilestoneHarness(level);
            Assert.IsTrue(h.Controller.TryMagicCast(25));
            var ray = h.Combat.ConfiguredProjectiles[0];
            Assert.AreEqual(new Vector3(width, 1f, 1f), ray.transform.localScale);
            Assert.AreEqual(Mathf.RoundToInt(projectMagics[(25, level)].damageRatio * 100f), ray.power);
            ray.CleanUp();
            Assert.AreEqual(Vector3.one, ray.transform.localScale);

            Assert.IsTrue(h.Controller.TryMagicCast(26));
            Assert.AreEqual(10 + instant, h.DataBase.playerStats.currentHp);
            Assert.IsFalse(h.Controller.TryMagicCast(26));
            h.EffectManager.AdvanceEffects(15f);
            Assert.AreEqual(10 + instant + 33, h.DataBase.playerStats.currentHp);

            Assert.IsTrue(h.Controller.TryMagicCast(30));
            Assert.AreEqual(mp, h.DataBase.playerStats.mp);
            Assert.AreEqual(mp, h.StatsManager.stats.mp);
            Assert.IsFalse(h.Controller.TryMagicCast(30));
            Assert.IsTrue(h.Controller.TryMagicCast(25));
            Assert.AreEqual(Mathf.RoundToInt(projectMagics[(25, level)].damageRatio * mp),
                h.Combat.ConfiguredProjectiles[1].power);
            h.EffectManager.AdvanceEffects(11f);
            Assert.AreEqual(100, h.StatsManager.stats.mp);
            Assert.AreEqual(80, h.DataBase.playerStats.atk);
            Assert.AreEqual(40, h.DataBase.playerStats.def);
        }

        [Test]
        public void Milestones_ManualRemovalDoesNotGrantFutureTicksOrDoubleRevert()
        {
            var h = MilestoneHarness(10);
            Assert.IsTrue(h.Controller.TryMagicCast(26));
            Assert.IsTrue(h.Controller.TryMagicCast(30));
            h.EffectManager.AdvanceEffects(0.51f);
            Assert.AreEqual(25, h.DataBase.playerStats.currentHp);
            h.DataBase.ClearPrayerAndSacrifice();
            h.DataBase.ClearPrayerAndSacrifice();
            h.EffectManager.AdvanceEffects(30f);
            Assert.AreEqual(25, h.DataBase.playerStats.currentHp);
            Assert.AreEqual(100, h.DataBase.playerStats.mp);
            Assert.AreEqual(40, h.DataBase.playerStats.def);
        }

        private static object InvokeProjectile(ProjectileController p, string method, params object[] args)
        {
            var m = typeof(ProjectileController).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(m);
            return m.Invoke(p, args);
        }

        [Test]
        public void Milestones_ShortLivedOrbReachesThirdStageAndResets()
        {
            var h = MilestoneHarness(10);
            Assert.IsTrue(h.Controller.TryBuildBibleCastContext(27, out BibleCastContext context));
            var p = CreateTestProjectile();
            p.lifeTime = 0.6f;
            p.damageMultiplier = 2f;
            p.CaptureInitialDefaults(true);
            p.ShootProjectile(100, -1f, 0, 0);
            p.ConfigureBibleCast(context, 100);
            InvokeProjectile(p, "UpdateOrbGrowth", 0.21f);
            Assert.AreEqual(-1.25f, p.transform.localScale.x);
            Assert.AreEqual(2.5f, p.damageMultiplier);
            InvokeProjectile(p, "UpdateOrbGrowth", 0.41f);
            Assert.AreEqual(-1.5f, p.transform.localScale.x);
            Assert.AreEqual(3f, p.damageMultiplier);
            p.CleanUp();
            Assert.AreEqual(2f, p.damageMultiplier);
            Assert.AreEqual(Vector3.one, p.transform.localScale);
        }

        [Test]
        public void Milestones_ShieldOverlapConsumesOnlyTheContactingPair()
        {
            var h = MilestoneHarness(5);
            Assert.IsTrue(h.Controller.TryMagicCast(28));
            var shield = h.Orbit.ConfiguredProjectiles[0];
            var bullet = CreateTestProjectile("Contact test");
            InvokeProjectile(bullet, "OnEnable");
            shield.transform.position = bullet.transform.position = new Vector3(50f, 50f, 0f);
            bullet.GetComponent<BoxCollider2D>().isTrigger = true;
            Physics2D.SyncTransforms();
            InvokeProjectile(shield, "CheckShieldContacts");
            Assert.IsFalse(bullet.gameObject.activeSelf);
            Assert.IsFalse(shield.gameObject.activeSelf);
            for (int i = 1; i < 4; ++i)
            {
                Assert.IsTrue(h.Orbit.ConfiguredProjectiles[i].gameObject.activeSelf);
                h.Orbit.ConfiguredProjectiles[i].CleanUp();
            }
        }

        [TestCase(4, 1f, false, 1f)]
        [TestCase(5, 1.25f, true, 1f)]
        [TestCase(9, 1.25f, true, 1f)]
        [TestCase(10, 1.5f, true, 2f)]
        public void Milestones_OrbAndShield(int level, float finalScale, bool blocks, float speed)
        {
            var h = MilestoneHarness(level);
            Assert.IsTrue(h.Controller.TryMagicCast(27));
            var orb = h.Combat.ConfiguredProjectiles[0];
            var other = h.Combat.ConfiguredProjectiles[1];
            InvokeProjectile(orb, "UpdateOrbGrowth", 0.49f);
            Assert.AreEqual(1f, orb.damageMultiplier);
            InvokeProjectile(orb, "UpdateOrbGrowth", 0.51f);
            Assert.AreEqual(level < 5 ? 1f : 1.25f, orb.damageMultiplier);
            InvokeProjectile(orb, "UpdateOrbGrowth", 1.01f);
            Assert.AreEqual(finalScale, orb.damageMultiplier);
            Assert.AreEqual(finalScale, orb.transform.localScale.y);
            Assert.AreEqual(1f, other.damageMultiplier);
            orb.CleanUp();
            Assert.AreEqual(1f, orb.damageMultiplier);
            Assert.AreEqual(Vector3.one, orb.transform.localScale);

            Assert.IsTrue(h.Controller.TryMagicCast(28));
            var shields = h.Orbit.ConfiguredProjectiles;
            Assert.AreEqual(4, shields.Count);
            var first = shields[0];
            float actualSpeed = first.BibleState.TryGetValue(BibleAbilityEffectKey.OrbitSpeedScale, out float multiplier)
                ? multiplier : 1f;
            Assert.AreEqual(speed, actualSpeed);
            Assert.AreEqual(false, InvokeProjectile(first, "TryBlockShot", other));
            var bullet = CreateTestProjectile("Enemy shot");
            InvokeProjectile(bullet, "OnEnable");
            bullet.isTrapProjectile = true;
            Assert.AreEqual(false, InvokeProjectile(first, "TryBlockShot", bullet));
            bullet.isTrapProjectile = false;
            bullet.areaDamage = true;
            Assert.AreEqual(false, InvokeProjectile(first, "TryBlockShot", bullet));
            bullet.areaDamage = false;
            Assert.AreEqual(blocks, InvokeProjectile(first, "TryBlockShot", bullet));
            Assert.AreEqual(!blocks, first.gameObject.activeSelf);
            Assert.AreEqual(!blocks, bullet.gameObject.activeSelf);
            Assert.AreEqual(false, InvokeProjectile(shields[1], "TryBlockShot", bullet));
            Assert.IsTrue(shields[1].gameObject.activeSelf);
            foreach (var shield in shields) shield.CleanUp();
        }

        #endregion

        #region 5. Snapshot Isolation & Pool Reuse Reset

        [Test]
        public void UpgradeMidFlightAndDuringActiveEffect_PreservesExistingAndAppliesNewLevelOnNextCast()
        {
            var customAbilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, BibleAbilityEffectKey.RayCleanse, 1f, "BIBLE_25_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };

            CastHarness harness = CreateCastHarness(
                maxHp: 200,
                currentHp: 100,
                maxSp: 300,
                currentSp: 300,
                mp: 100,
                atk: 100,
                def: 40,
                customAbilities: customAbilities);
            harness.Combat.ProjectileFactory = () => CreateTestProjectile("SnapshotProj");

            // 1. Lv.5에서 광선 발사 후 Lv.10으로 강화해도 기존 투사체는 Lv.5 스냅샷 유지
            harness.DataBase.SetBibleLevel(25, 5);
            Assert.IsTrue(harness.Controller.TryMagicCast(25));
            ProjectileController firstProjectile = harness.Combat.ConfiguredProjectiles[0];
            Assert.AreEqual(5, firstProjectile.BibleState.BibleLevel);
            Assert.AreEqual(1, firstProjectile.BibleState.ActiveEffectCount);
            Assert.IsTrue(firstProjectile.BibleState.HasEffect(BibleAbilityEffectKey.RayCleanse));
            Assert.IsFalse(firstProjectile.BibleState.HasEffect(BibleAbilityEffectKey.RayWidthScale));

            // 강화 후 다음 시전은 재장착 없이 즉시 Lv.10 적용
            harness.DataBase.SetBibleLevel(25, 10);
            Assert.IsTrue(harness.Controller.TryMagicCast(25));
            ProjectileController secondProjectile = harness.Combat.ConfiguredProjectiles[1];

            // 첫 번째 투사체는 여전히 Lv.5 값 유지
            Assert.AreEqual(5, firstProjectile.BibleState.BibleLevel);
            Assert.AreEqual(1, firstProjectile.BibleState.ActiveEffectCount);
            Assert.IsFalse(firstProjectile.BibleState.HasEffect(BibleAbilityEffectKey.RayWidthScale));

            // 두 번째 투사체는 Lv.10 값 적용
            Assert.AreEqual(10, secondProjectile.BibleState.BibleLevel);
            Assert.AreEqual(2, secondProjectile.BibleState.ActiveEffectCount);
            Assert.IsTrue(secondProjectile.BibleState.HasEffect(BibleAbilityEffectKey.RayCleanse));
            Assert.IsTrue(secondProjectile.BibleState.HasEffect(BibleAbilityEffectKey.RayWidthScale));

            // 2. 희생 Lv.5 시전(atkRatio 0.7 -> +70, defRatio 0.7 -> -28) 후 유지 중 Lv.10 강화
            harness.DataBase.SetBibleLevel(30, 5);
            Assert.IsTrue(harness.Controller.TryMagicCast(30));
            Assert.AreEqual(170, harness.DataBase.playerStats.atk);
            Assert.AreEqual(12, harness.DataBase.playerStats.def);

            // 유지 중 Lv.10으로 강화해도 현재 유지 중인 효과 수치가 바뀌지 않으며, 종료 시 정확히 원복된다.
            harness.DataBase.SetBibleLevel(30, 10);
            Assert.AreEqual(170, harness.DataBase.playerStats.atk);
            Assert.AreEqual(12, harness.DataBase.playerStats.def);

            harness.EffectManager.AdvanceEffects(10.5f);
            Assert.AreEqual(100, harness.DataBase.playerStats.atk);
            Assert.AreEqual(40, harness.DataBase.playerStats.def);

            // 다음 시전부터 Lv.10(atkRatio 1.0 -> +100, defRatio 1.0 -> -40) 적용
            Assert.IsTrue(harness.Controller.TryMagicCast(30));
            Assert.AreEqual(200, harness.DataBase.playerStats.atk);
            Assert.AreEqual(0, harness.DataBase.playerStats.def);
        }

        [Test]
        public void ProjectileController_PoolReturnAndReborrow_ResetsAllRuntimeState()
        {
            ProjectileController proj = CreateTestProjectile("PooledBibleProj");
            IObjectPool<GameObject> pool = null;
            pool = new ObjectPool<GameObject>(
                createFunc: () => proj.gameObject,
                actionOnGet: go => go.SetActive(true),
                actionOnRelease: go => go.SetActive(false),
                actionOnDestroy: go => UnityEngine.Object.DestroyImmediate(go),
                collectionCheck: false,
                defaultCapacity: 1,
                maxSize: 1);
            proj.Pool = pool;

            var lv10Abilities = new Dictionary<(int, int), BibleAbilityDefinition>
            {
                { (25, 5), new BibleAbilityDefinition(25, 5, BibleAbilityEffectKey.RayCleanse, 1f, "BIBLE_25_L5") },
                { (25, 10), new BibleAbilityDefinition(25, 10, BibleAbilityEffectKey.RayWidthScale, 1.25f, "BIBLE_25_L10") },
            };
            BibleAbilityResolution lv10Res = BibleAbilityResolver.Resolve(25, 10, lv10Abilities);
            var lv10Ctx = new BibleCastContext(projectMagics[(25, 10)], 10, lv10Res);

            // Lv.10 상태로 대여 및 변형 (배율·스케일·콜라이더·대상·카운터·이벤트)
            proj.ConfigureBibleCast(lv10Ctx, 100);
            proj.power = 100;
            proj.damageMultiplier = 2.5f;
            proj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            BoxCollider2D box = proj.GetComponent<BoxCollider2D>();
            box.size = new Vector2(3.75f, 3.0f);
            proj.BibleState.PowerScale = 1.45f;
            proj.BibleState.ActionCounter = 3;
            proj.BibleState.TryRegisterHitTarget(101);
            proj.BibleState.TryRegisterHitTarget(202);
            int staleEventCalls = 0;
            proj.BibleState.OnReleasedOrExpired += _ => staleEventCalls++;

            // 풀 반환 (중복 CleanUp 호출 시 이중 반환이 발생하지 않는지도 함께 확인)
            int releaseCount = 0;
            pool = new ObjectPool<GameObject>(
                createFunc: () => proj.gameObject,
                actionOnGet: go => go.SetActive(true),
                actionOnRelease: go =>
                {
                    releaseCount++;
                    go.SetActive(false);
                },
                actionOnDestroy: go => UnityEngine.Object.DestroyImmediate(go),
                collectionCheck: true,
                defaultCapacity: 1,
                maxSize: 1);
            proj.Pool = pool;

            proj.CleanUp();
            proj.CleanUp();

            Assert.AreEqual(1, releaseCount, "CleanUp 중복 호출 시 풀 이중 반환이 발생하면 안 된다.");
            Assert.IsFalse(proj.gameObject.activeSelf);
            Assert.AreEqual(0, proj.power);
            Assert.AreEqual(1f, proj.damageMultiplier, 1e-6f);
            Assert.AreEqual(Vector3.one, proj.transform.localScale);
            Assert.AreEqual(new Vector2(1.5f, 3.0f), box.size);
            Assert.AreEqual(new Vector2(0.1f, 0.2f), box.offset);
            Assert.IsFalse(proj.BibleState.IsConfigured);
            Assert.AreEqual(0, proj.BibleState.MagicId);
            Assert.AreEqual(0, proj.BibleState.BibleLevel);
            Assert.AreEqual(0, proj.BibleState.ActiveEffectCount);
            Assert.AreEqual(1f, proj.BibleState.PowerScale, 1e-6f);
            Assert.AreEqual(0, proj.BibleState.ActionCounter);
            Assert.AreEqual(0, proj.BibleState.HitTargetIds.Count);
            Assert.IsFalse(proj.BibleState.HasReleaseListeners);
            Assert.AreEqual(0, staleEventCalls);

            // 같은 풀 인스턴스를 Lv.4로 재대여 시 이전 상태 누수 없음
            GameObject reborrowed = pool.Get();
            Assert.AreSame(proj.gameObject, reborrowed);

            BibleAbilityResolution lv4Res = BibleAbilityResolver.Resolve(25, 4, lv10Abilities);
            var lv4Ctx = new BibleCastContext(projectMagics[(25, 4)], 4, lv4Res);
            proj.ConfigureBibleCast(lv4Ctx, 65);

            Assert.IsTrue(proj.BibleState.IsConfigured);
            Assert.AreEqual(4, proj.BibleState.BibleLevel);
            Assert.AreEqual(0, proj.BibleState.ActiveEffectCount);
            Assert.IsFalse(proj.BibleState.HasEffect(BibleAbilityEffectKey.RayCleanse));
            Assert.IsFalse(proj.BibleState.HasEffect(BibleAbilityEffectKey.RayWidthScale));
            Assert.AreEqual(0, proj.BibleState.ActionCounter);
            Assert.AreEqual(0, proj.BibleState.HitTargetIds.Count);
            Assert.AreEqual(1f, proj.damageMultiplier, 1e-6f);
            Assert.AreEqual(Vector3.one, proj.transform.localScale);
            Assert.AreEqual(new Vector2(1.5f, 3.0f), box.size);
        }

        [Test]
        public void SaveData_DoesNotStoreUnlockFlags_AndMissingBibleLevelDefaultsToLv1()
        {
            FieldInfo[] fields = typeof(SaveData).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (FieldInfo field in fields)
            {
                StringAssert.DoesNotContain("AbilityUnlock", field.Name, "해금 여부를 세이브에 추가하지 않는다.");
                StringAssert.DoesNotContain("bibleAbilit", field.Name, "해금 여부를 세이브에 추가하지 않는다.");
            }

            CastHarness harness = CreateCastHarness();
            // bibleLevels에 기록이 없는 바이블은 기본 Lv.1로 재계산된다.
            Assert.AreEqual(1, harness.DataBase.GetBibleLevel(25));
            Assert.IsTrue(harness.Controller.TryBuildBibleCastContext(25, out BibleCastContext ctx));
            Assert.AreEqual(1, ctx.Level);
        }

        #endregion
    }
}
#endif

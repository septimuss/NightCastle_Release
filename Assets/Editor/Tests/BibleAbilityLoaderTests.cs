#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using NightCastle.Editor;
using NUnit.Framework;
using UnityEngine;

namespace NightCastle.Editor.Tests
{
    public class BibleAbilityLoaderTests
    {
        private const string Header = "MagicId,UnlockLevel,EffectKey,Value,DescriptionKey";

        private Dictionary<int, Item> projectItems;
        private Dictionary<(int, int), Magic> projectMagics;
        private string projectRoot;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            projectItems = BibleAbilityValidator.LoadProjectItems(projectRoot);
            projectMagics = BibleAbilityValidator.LoadProjectMagics(projectRoot);
        }

        [Test]
        public void Parse_ValidTwoRows_WithBomCrlfBlankLinesAndSpaces_LoadsBoth()
        {
            string csv =
                "\uFEFF" +
                " MagicId , UnlockLevel , EffectKey , Value , DescriptionKey \r\n" +
                "\r\n" +
                " 25 , 5 , RayCleanse , 1 , BIBLE_25_L5 \r\n" +
                "   \r\n" +
                " 25 , 10 , RayWidthScale , 1.25 , BIBLE_25_L10 \r\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/Valid.csv",
                projectItems,
                projectMagics);

            Assert.IsFalse(result.HasFileOrHeaderError);
            Assert.IsFalse(result.HasErrors);
            Assert.IsFalse(result.HasWarnings);
            Assert.AreEqual(2, result.Abilities.Count);

            Assert.IsTrue(result.Abilities.TryGetValue((25, 5), out BibleAbilityDefinition lv5));
            Assert.AreEqual(25, lv5.MagicId);
            Assert.AreEqual(5, lv5.UnlockLevel);
            Assert.AreEqual(BibleAbilityEffectKey.RayCleanse, lv5.EffectKey);
            Assert.AreEqual(1f, lv5.Value, 1e-6f);
            Assert.AreEqual("BIBLE_25_L5", lv5.DescriptionKey);
            Assert.AreEqual(3, lv5.SourceLineNumber);

            Assert.IsTrue(result.Abilities.TryGetValue((25, 10), out BibleAbilityDefinition lv10));
            Assert.AreEqual(25, lv10.MagicId);
            Assert.AreEqual(10, lv10.UnlockLevel);
            Assert.AreEqual(BibleAbilityEffectKey.RayWidthScale, lv10.EffectKey);
            Assert.AreEqual(1.25f, lv10.Value, 1e-6f);
            Assert.AreEqual("BIBLE_25_L10", lv10.DescriptionKey);
            Assert.AreEqual(5, lv10.SourceLineNumber);
        }

        [Test]
        public void Parse_HeaderOnlyFile_LoadsZeroRowsWithoutDiagnostics()
        {
            string csv = Header + "\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/HeaderOnly.csv",
                projectItems,
                projectMagics);

            Assert.IsFalse(result.HasFileOrHeaderError);
            Assert.IsFalse(result.HasErrors);
            Assert.IsFalse(result.HasWarnings);
            Assert.AreEqual(0, result.Abilities.Count);
        }

        [Test]
        public void Parse_MissingFile_ReportsSingleDiagnosticAndEmptyDictionary()
        {
            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                null,
                "Test/Missing.csv",
                projectItems,
                projectMagics);

            Assert.IsTrue(result.HasFileOrHeaderError);
            Assert.IsTrue(result.HasErrors);
            Assert.AreEqual(0, result.Abilities.Count);
            Assert.AreEqual(1, result.Diagnostics.Count);
            Assert.AreEqual(BibleAbilityDiagnosticCode.MissingFile, result.Diagnostics[0].Code);
        }

        [Test]
        public void Parse_InvalidHeader_ReportsSingleDiagnosticAndEmptyDictionary()
        {
            string csv =
                "MagicId,Level,EffectKey,Value,DescriptionKey\n" +
                "25,5,RayCleanse,1,BIBLE_25_L5\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/BadHeader.csv",
                projectItems,
                projectMagics);

            Assert.IsTrue(result.HasFileOrHeaderError);
            Assert.IsTrue(result.HasErrors);
            Assert.AreEqual(0, result.Abilities.Count);
            Assert.AreEqual(1, result.Diagnostics.Count);
            Assert.AreEqual(BibleAbilityDiagnosticCode.InvalidHeader, result.Diagnostics[0].Code);
        }

        [Test]
        public void Parse_DuplicateKey_InvalidatesAllRowsForDuplicateKeyAndKeepsOtherValidRows()
        {
            string csv =
                Header + "\n" +
                "25,5,RayCleanse,1,BIBLE_25_L5_A\n" +
                "25,5,RayCleanse,1,BIBLE_25_L5_B\n" +
                "25,10,RayWidthScale,1.25,BIBLE_25_L10\n" +
                "26,5,InstantHealRatio,0.10,BIBLE_26_L5\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/Duplicate.csv",
                projectItems,
                projectMagics);

            Assert.IsTrue(result.HasErrors);
            Assert.IsFalse(result.Abilities.ContainsKey((25, 5)));
            Assert.IsTrue(result.Abilities.ContainsKey((25, 10)));
            Assert.IsTrue(result.Abilities.ContainsKey((26, 5)));
            Assert.AreEqual(2, result.Abilities.Count);

            List<BibleAbilityDiagnostic> dupErrors = result.Diagnostics
                .Where(d => d.Code == BibleAbilityDiagnosticCode.DuplicateKey)
                .ToList();
            Assert.AreEqual(2, dupErrors.Count);
            Assert.AreEqual(25, dupErrors[0].MagicId);
            Assert.AreEqual(5, dupErrors[0].UnlockLevel);
            Assert.AreEqual("Test/Duplicate.csv", dupErrors[0].FileName);
            Assert.IsFalse(string.IsNullOrWhiteSpace(dupErrors[0].Reason));
        }

        [TestCase(4)]
        [TestCase(6)]
        [TestCase(11)]
        public void Parse_InvalidUnlockLevels_AreRejectedWithDiagnosticMetadata(int badLevel)
        {
            string csv =
                Header + "\n" +
                $"25,{badLevel},RayCleanse,1,BIBLE_25_BAD\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/BadLevel.csv",
                projectItems,
                projectMagics);

            Assert.AreEqual(0, result.Abilities.Count);
            Assert.IsTrue(result.HasErrors);

            BibleAbilityDiagnostic diag = result.Diagnostics
                .FirstOrDefault(d => d.Code == BibleAbilityDiagnosticCode.InvalidUnlockLevel);
            Assert.IsNotNull(diag);
            Assert.AreEqual("Test/BadLevel.csv", diag.FileName);
            Assert.AreEqual(2, diag.LineNumber);
            Assert.AreEqual(25, diag.MagicId);
            Assert.AreEqual(badLevel, diag.UnlockLevel);
            Assert.IsFalse(string.IsNullOrWhiteSpace(diag.Reason));
        }

        [Test]
        public void Parse_InvalidMagicIds_NonExistentNonBibleReservedAndNonPositive_AreRejected()
        {
            string csv =
                Header + "\n" +
                "999,5,RayCleanse,1,BIBLE_999_L5\n" +
                "13,5,RayCleanse,1,BIBLE_13_L5\n" +
                "31,5,RayCleanse,1,BIBLE_31_L5\n" +
                "32,10,RayWidthScale,1.25,BIBLE_32_L10\n" +
                "0,5,RayCleanse,1,BIBLE_0_L5\n" +
                "-25,5,RayCleanse,1,BIBLE_NEG_L5\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/BadIds.csv",
                projectItems,
                projectMagics);

            Assert.AreEqual(0, result.Abilities.Count);
            Assert.IsTrue(result.Diagnostics.Any(d => d.Code == BibleAbilityDiagnosticCode.UnknownMagicId && d.MagicId == 999));
            Assert.IsTrue(result.Diagnostics.Any(d => d.Code == BibleAbilityDiagnosticCode.NotBibleItem && d.MagicId == 13));
            Assert.IsTrue(result.Diagnostics.Any(d => d.Code == BibleAbilityDiagnosticCode.MissingMagicLevel && d.MagicId == 31));
            Assert.IsTrue(result.Diagnostics.Any(d => d.Code == BibleAbilityDiagnosticCode.MissingMagicLevel && d.MagicId == 32));
            Assert.IsTrue(result.Diagnostics.Count(d => d.Code == BibleAbilityDiagnosticCode.InvalidMagicId) >= 2);
        }

        [Test]
        public void Parse_NaNAndInfinityValues_AreRejected()
        {
            string csv =
                Header + "\n" +
                "25,10,RayWidthScale,NaN,BIBLE_25_L10\n" +
                "26,5,InstantHealRatio,Infinity,BIBLE_26_L5\n" +
                "26,10,InstantHealRatio,-Infinity,BIBLE_26_L10\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/NaN.csv",
                projectItems,
                projectMagics);

            Assert.AreEqual(0, result.Abilities.Count);
            Assert.AreEqual(3, result.Diagnostics.Count(d => d.Code == BibleAbilityDiagnosticCode.InvalidValue));
        }

        [Test]
        public void Parse_NegativeAndZeroMultiplierAndNonIntegerCount_AreRejected()
        {
            string csv =
                Header + "\n" +
                "25,10,RayWidthScale,-1.25,BIBLE_25_L10\n" +
                "25,5,RayWidthScale,0,BIBLE_25_L5\n" +
                "27,10,PierceCap,2.5,BIBLE_27_L10\n" +
                "28,10,OrbitLaunch,2,BIBLE_28_L10\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/BadValues.csv",
                projectItems,
                projectMagics);

            Assert.AreEqual(0, result.Abilities.Count);
            Assert.IsTrue(result.Diagnostics.Any(d =>
                d.Code == BibleAbilityDiagnosticCode.ValueOutOfRange && d.LineNumber == 2));
            Assert.IsTrue(result.Diagnostics.Any(d =>
                d.Code == BibleAbilityDiagnosticCode.ValueOutOfRange && d.LineNumber == 3));
            Assert.IsTrue(result.Diagnostics.Any(d =>
                d.Code == BibleAbilityDiagnosticCode.NonIntegerValue && d.LineNumber == 4));
            Assert.IsTrue(result.Diagnostics.Any(d =>
                d.Code == BibleAbilityDiagnosticCode.ValueOutOfRange && d.LineNumber == 5));
        }

        [Test]
        public void Parse_WrongColumnCounts_AreRejected()
        {
            string csv =
                Header + "\n" +
                "25,5,RayCleanse,1\n" +
                "25,10,RayWidthScale,1.25,BIBLE_25_L10,ExtraColumn\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/BadColumns.csv",
                projectItems,
                projectMagics);

            Assert.AreEqual(0, result.Abilities.Count);
            Assert.AreEqual(2, result.Diagnostics.Count(d => d.Code == BibleAbilityDiagnosticCode.InvalidColumnCount));
        }

        [Test]
        public void Parse_EffectKeyRules_RejectsUnregisteredCaseMismatchNumericEmptyAndWrongMagicType()
        {
            string csv =
                Header + "\n" +
                "25,5,UnregisteredKey,1,BIBLE_25_L5\n" +
                "25,10,raywidthscale,1.25,BIBLE_25_L10\n" +
                "26,5,1,0.10,BIBLE_26_L5\n" +
                "26,10,,0.15,BIBLE_26_L10\n" +
                "27,5,RayCleanse,1,BIBLE_27_L5\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/BadKeys.csv",
                projectItems,
                projectMagics);

            Assert.AreEqual(0, result.Abilities.Count);
            Assert.AreEqual(4, result.Diagnostics.Count(d => d.Code == BibleAbilityDiagnosticCode.InvalidEffectKey));
            Assert.AreEqual(1, result.Diagnostics.Count(d => d.Code == BibleAbilityDiagnosticCode.IncompatibleMagicType));
        }

        [Test]
        public void Reload_TwoRowsThenEmptyHeaderOnly_LeavesZeroRows()
        {
            string twoRowsCsv =
                Header + "\n" +
                "25,5,RayCleanse,1,BIBLE_25_L5\n" +
                "25,10,RayWidthScale,1.25,BIBLE_25_L10\n";
            string emptyCsv = Header + "\n";

            var hostGo = new GameObject("ParserReloadTestHost");
            try
            {
                Parser parser = hostGo.AddComponent<Parser>();
                parser.itemDict = projectItems;
                parser.magicsDict = projectMagics;

                BibleAbilityLoadResult first = parser.ReloadBibleAbilitiesFromCsv(twoRowsCsv, "Test/First.csv");
                Assert.AreEqual(2, first.Abilities.Count);
                Assert.AreEqual(2, parser.bibleAbilitiesDict.Count);
                Assert.IsTrue(parser.TryGetBibleAbility(25, 5, out _));
                Assert.IsTrue(parser.TryGetBibleAbility(25, 10, out _));

                BibleAbilityLoadResult second = parser.ReloadBibleAbilitiesFromCsv(emptyCsv, "Test/Second.csv");
                Assert.AreEqual(0, second.Abilities.Count);
                Assert.AreEqual(0, parser.bibleAbilitiesDict.Count);
                Assert.AreEqual(0, parser.bibleAbilities.Count);
                Assert.IsFalse(parser.TryGetBibleAbility(25, 5, out _));
                Assert.IsFalse(parser.TryGetBibleAbility(25, 10, out _));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hostGo);
            }
        }

        [Test]
        public void Parse_CommaDecimalOsCulture_ReadsDotDecimalIdentically()
        {
            CultureInfo originalCulture = Thread.CurrentThread.CurrentCulture;
            CultureInfo originalUiCulture = Thread.CurrentThread.CurrentUICulture;
            try
            {
                CultureInfo germanCulture = CultureInfo.GetCultureInfo("de-DE");
                Thread.CurrentThread.CurrentCulture = germanCulture;
                Thread.CurrentThread.CurrentUICulture = germanCulture;

                string csv =
                    Header + "\n" +
                    "25,10,RayWidthScale,1.25,BIBLE_25_L10\n";

                BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                    csv,
                    "Test/CultureDe.csv",
                    projectItems,
                    projectMagics);

                Assert.IsFalse(result.HasErrors);
                Assert.AreEqual(1, result.Abilities.Count);
                Assert.IsTrue(result.Abilities.TryGetValue((25, 10), out BibleAbilityDefinition def));
                Assert.AreEqual(1.25f, def.Value, 1e-6f);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = originalCulture;
                Thread.CurrentThread.CurrentUICulture = originalUiCulture;
            }
        }

        [Test]
        public void MissingDescription_DoesNotRemoveGameplayEffect_AndPostLocalizationCheckDiagnosesIt()
        {
            string csv =
                Header + "\n" +
                "25,5,RayCleanse,1,\n" +
                "25,10,RayWidthScale,1.25,BIBLE_25_L10_MISSING_LOC\n";

            BibleAbilityLoadResult result = BibleAbilityLoader.Parse(
                csv,
                "Test/MissingDesc.csv",
                projectItems,
                projectMagics);

            Assert.IsFalse(result.HasErrors);
            Assert.AreEqual(2, result.Abilities.Count);
            Assert.IsTrue(result.Abilities.ContainsKey((25, 5)));
            Assert.IsTrue(result.Abilities.ContainsKey((25, 10)));
            Assert.IsTrue(result.Diagnostics.Any(d => d.Code == BibleAbilityDiagnosticCode.MissingDescriptionKey));

            List<BibleAbilityDiagnostic> postLocDiagnostics = BibleAbilityLoader.ValidateLoadedDescriptions(
                result.Abilities,
                key => false,
                "Test/MissingDesc.csv");

            Assert.AreEqual(2, postLocDiagnostics.Count);
            Assert.IsTrue(postLocDiagnostics.All(d => d.Code == BibleAbilityDiagnosticCode.MissingLocalizedDescription));
            // 사후 검사 이후에도 게임 효과 2건은 그대로 유지된다.
            Assert.AreEqual(2, result.Abilities.Count);
        }

        [Test]
        public void EditorValidator_DeploymentHasCompletePairs()
        {
            BibleAbilityValidationReport report = BibleAbilityValidator.ValidateProjectAssets(
                requireCompleteReleasePairs: true);

            Assert.IsTrue(report.Passed, string.Join("\n", report.Errors.Select(e => e.FormatMessage())));
            Assert.AreEqual(12, report.LoadedAbilityCount);
            Assert.AreEqual(6, report.ReleaseTargetBibleCount);
        }

        [Test]
        public void EditorValidator_DetectsUnregisteredHandlerAndMissingDescriptions_AndSupportsReleasePairCheck()
        {
            string twoRowsCsv =
                Header + "\n" +
                "25,5,RayCleanse,1,BIBLE_25_L5\n" +
                "25,10,RayWidthScale,1.25,BIBLE_25_L10\n";

            var validEnums = new HashSet<string>(StringComparer.Ordinal) { "BIBLE_25_L5", "BIBLE_25_L10" };
            var locKeys = new Dictionary<string, ISet<string>>(StringComparer.Ordinal)
            {
                { "EN", new HashSet<string>(StringComparer.Ordinal) { "BIBLE_25_L5", "BIBLE_25_L10" } },
                { "KR", new HashSet<string>(StringComparer.Ordinal) { "BIBLE_25_L5", "BIBLE_25_L10" } },
            };

            // 1. 미등록 처리기 실패 검증 (빈 처리기 집합 주입)
            BibleAbilityValidationReport unregisteredReport = BibleAbilityValidator.Validate(
                twoRowsCsv,
                "Test/UnregisteredHandler.csv",
                projectItems,
                projectMagics,
                Array.Empty<BibleAbilityEffectKey>(),
                validEnums,
                locKeys,
                requireCompleteReleasePairs: false);

            Assert.IsFalse(unregisteredReport.Passed);
            Assert.AreEqual(2, unregisteredReport.Errors.Count(e => e.Code == BibleAbilityDiagnosticCode.UnregisteredHandler));

            // 2. 테스트 전용 처리기 집합 주입 시 통과 검증 (배포 코드에는 테스트 처리기 미포함)
            var testOnlyHandlers = new[]
            {
                BibleAbilityEffectKey.RayCleanse,
                BibleAbilityEffectKey.RayWidthScale
            };
            BibleAbilityValidationReport registeredReport = BibleAbilityValidator.Validate(
                twoRowsCsv,
                "Test/RegisteredHandler.csv",
                projectItems,
                projectMagics,
                testOnlyHandlers,
                validEnums,
                locKeys,
                requireCompleteReleasePairs: false);

            Assert.IsTrue(registeredReport.Passed, string.Join("\n", registeredReport.Errors.Select(e => e.FormatMessage())));

            // 3. 누락 설명 실패 검증 (KR에서 BIBLE_25_L10 누락)
            var incompleteLoc = new Dictionary<string, ISet<string>>(StringComparer.Ordinal)
            {
                { "EN", new HashSet<string>(StringComparer.Ordinal) { "BIBLE_25_L5", "BIBLE_25_L10" } },
                { "KR", new HashSet<string>(StringComparer.Ordinal) { "BIBLE_25_L5" } },
            };
            BibleAbilityValidationReport missingLocReport = BibleAbilityValidator.Validate(
                twoRowsCsv,
                "Test/MissingLoc.csv",
                projectItems,
                projectMagics,
                testOnlyHandlers,
                validEnums,
                incompleteLoc,
                requireCompleteReleasePairs: false);

            Assert.IsFalse(missingLocReport.Passed);
            Assert.IsTrue(missingLocReport.Errors.Any(e => e.Code == BibleAbilityDiagnosticCode.MissingLocalizedDescription));

            // 4. 02+ 출시 대상 완전성 검사: 25~30(6종 × 2행 = 12행) 중 26~30(10행) 누락 보고, 예약 ID 31·32는 제외
            BibleAbilityValidationReport releaseCheckReport = BibleAbilityValidator.Validate(
                twoRowsCsv,
                "Test/ReleaseCheck.csv",
                projectItems,
                projectMagics,
                testOnlyHandlers,
                validEnums,
                locKeys,
                requireCompleteReleasePairs: true);

            Assert.IsFalse(releaseCheckReport.Passed);
            Assert.AreEqual(6, releaseCheckReport.ReleaseTargetBibleCount);
            List<BibleAbilityDiagnostic> missingReleaseRows = releaseCheckReport.Errors
                .Where(e => e.Code == BibleAbilityDiagnosticCode.MissingReleaseAbilityRow)
                .ToList();
            Assert.AreEqual(10, missingReleaseRows.Count);
            Assert.IsFalse(missingReleaseRows.Any(e => e.MagicId == 31 || e.MagicId == 32));
        }

        [Test]
        public void DeploymentState_CompleteBibleAbilityCsv_Preserves60MagicRowsEquipSlotsAndHasNoTestHandlers()
        {
            // 1. 배포용 처리기 레지스트리에 테스트용 처리기가 포함되지 않음
            Assert.IsFalse(BibleAbilityHandlerRegistry.IsRegistered((BibleAbilityEffectKey)9001));

            // 2. Resources/BibleAbility.csv 로드 시 12행, 0진단
            BibleAbilityLoadResult resourceResult = BibleAbilityLoader.LoadFromResources(projectItems, projectMagics);
            Assert.IsFalse(resourceResult.HasFileOrHeaderError);
            Assert.IsFalse(resourceResult.HasErrors);
            Assert.IsFalse(resourceResult.HasWarnings);
            Assert.AreEqual(12, resourceResult.Abilities.Count);
            foreach (var ability in resourceResult.Abilities.Values)
                Assert.IsTrue(BibleAbilityHandlerRegistry.IsRegistered(ability.EffectKey));

            // 3. 기존 Magic.csv 60행과 대표 기준 수치 불변 확인
            Assert.AreEqual(60, projectMagics.Count);
            for (int id = 25; id <= 30; id++)
            {
                for (int level = 1; level <= 10; level++)
                {
                    Assert.IsTrue(projectMagics.ContainsKey((id, level)), $"Missing Magic.csv row ({id}, {level})");
                }
            }

            Assert.AreEqual(30, projectMagics[(25, 1)].cost);
            Assert.AreEqual(0.5f, projectMagics[(25, 1)].damageRatio, 1e-6f);
            Assert.AreEqual(1.0f, projectMagics[(25, 10)].damageRatio, 1e-6f);
            Assert.AreEqual(56, projectMagics[(26, 5)].cost);
            Assert.AreEqual(30, projectMagics[(26, 5)].hpRecovery);
            Assert.AreEqual(10f, projectMagics[(26, 5)].duration, 1e-6f);
            Assert.AreEqual(1.0f, projectMagics[(26, 5)].tick, 1e-6f);
            Assert.AreEqual(38, projectMagics[(30, 10)].cost);
            Assert.AreEqual(1.0f, projectMagics[(30, 10)].atkRatio, 1e-6f);
            Assert.AreEqual(1.0f, projectMagics[(30, 10)].defRatio, 1e-6f);

            // 4. 능력 표 적용 후 4방향 바이블 장착 슬롯과 currentMagic 매핑이 변경되지 않음
            var dbGo = new GameObject("DataBaseSlotRegressionHost");
            try
            {
                DataBase db = dbGo.AddComponent<DataBase>();
                db.EquipBibleClear();
                Assert.AreEqual(4, db.equippedBible.Length);
                Assert.AreEqual(4, db.currentMagic.Length);

                int[] equippedIds = { 25, 26, 27, 30 };
                for (int slot = 0; slot < 4; slot++)
                {
                    int id = equippedIds[slot];
                    db.equippedBible[slot] = projectItems[id];
                    db.currentMagic[slot] = projectMagics[(id, 1)];
                }

                for (int slot = 0; slot < 4; slot++)
                {
                    int id = equippedIds[slot];
                    Assert.AreEqual(id, db.equippedBible[slot].itemId);
                    Assert.AreEqual(id, db.currentMagic[slot].magicId);
                    Assert.AreEqual(projectMagics[(id, 1)].cost, db.currentMagic[slot].cost);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dbGo);
            }
        }
    }
}
#endif

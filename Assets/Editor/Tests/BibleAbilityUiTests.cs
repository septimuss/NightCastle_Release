#if UNITY_EDITOR
using NUnit.Framework;

namespace NightCastle.Editor.Tests
{
    public class BibleAbilityUiTests
    {
        [TestCase(BibleAbilityEffectKey.RayCleanse, 1f, "")]
        [TestCase(BibleAbilityEffectKey.RayWidthScale, 1.25f, "+25%")]
        [TestCase(BibleAbilityEffectKey.InstantHealRatio, 0.15f, "15%")]
        [TestCase(BibleAbilityEffectKey.RiskDurationBonus, 2f, "2s")]
        [TestCase(BibleAbilityEffectKey.PierceCap, 3f, "3")]
        public void FormatUnits(BibleAbilityEffectKey key, float amount, string expected)
        {
            var d = new BibleAbilityDefinition(25, 5, key, amount, "TEST");
            var row = new BibleAbilityMilestone(d, BibleAbilityMilestoneState.Active);
            Assert.AreEqual(expected, BibleAbilityTextFormatter.ValueText(row));
        }

        [TestCase(4, BibleAbilityMilestoneState.Locked)]
        [TestCase(5, BibleAbilityMilestoneState.Active)]
        [TestCase(9, BibleAbilityMilestoneState.Active)]
        [TestCase(10, BibleAbilityMilestoneState.Superseded)]
        public void HealUsesReplacement(int level, BibleAbilityMilestoneState state)
        {
            var a = new BibleAbilityDefinition(26, 5, BibleAbilityEffectKey.InstantHealRatio, 0.1f, "BIBLE_26_L5");
            var b = new BibleAbilityDefinition(26, 10, BibleAbilityEffectKey.InstantHealRatio, 0.15f, "BIBLE_26_L10");
            var rows = BibleAbilityResolver.GetMilestones(26, level, a, b);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(state, rows[0].State);
            Assert.AreEqual(level == 10, rows[1].IsActive);
        }
    }
}
#endif

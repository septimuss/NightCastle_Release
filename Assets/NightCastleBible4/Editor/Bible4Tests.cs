#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEngine;
using NightCastle.Editor;

namespace NightCastle.Bible4.Editor
{
    public class Bible4Tests
    {
        [Test]
        public void SettingsAndResources()
        {
            Assert.IsTrue(Bible4Check.Check());
            var s=ScriptableObject.CreateInstance<HolySpiritSettings>();
            try
            {
                Assert.AreEqual(3,s.maxAttacks);
                Assert.IsTrue(s.Valid);
                s.maxAttacks=0;
                Assert.IsFalse(s.Valid);
                s.maxAttacks=5;
                Assert.IsTrue(s.Valid);
                s.projectileLifetime=float.NaN;
                Assert.IsFalse(s.Valid);
            }
            finally { Object.DestroyImmediate(s); }
        }
        [Test]
        public void BoundaryAndHighSpeed()
        {
            Assert.IsTrue(SanctuaryZone.Entry(new Vector2(-5,0),new Vector2(5,0),Vector2.zero,2,out var t));
            Assert.AreEqual(.3f,t,.00001f);
            Assert.IsTrue(SanctuaryZone.Entry(new Vector2(-5,2),new Vector2(5,2),Vector2.zero,2,out t));
            Assert.AreEqual(.5f,t,.00001f);
            Assert.IsTrue(SanctuaryZone.Entry(Vector2.right*3,Vector2.right*3,Vector2.zero,3,out t));
            Assert.AreEqual(0f,t);
            Assert.IsFalse(SanctuaryZone.Entry(Vector2.right*3,Vector2.right*4,Vector2.zero,2.5f,out _));
            Assert.IsFalse(SanctuaryZone.Entry(Vector2.left*4,Vector2.left*3,Vector2.zero,2.5f,out _));
        }
        [Test]
        public void GrowthAndMilestones()
        {
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            var items=BibleAbilityValidator.LoadProjectItems(root);
            var levels=BibleAbilityValidator.LoadProjectMagics(root);
            var rows=BibleAbilityLoader.LoadFromResources(items,levels);
            Assert.IsFalse(rows.HasErrors);
            Assert.IsFalse(items.ContainsKey(34));
            Assert.AreEqual(EItemSubType.transform,items[32].itemSubType);
            for (int level=1;level<=10;level++)
            {
                BibleCastContext Read(int id) => new BibleCastContext(levels[(id,level)],level,
                    BibleAbilityResolver.Resolve(id,level,rows.Abilities));
                var zone=Read(31);
                Assert.AreEqual(level+4,zone.Duration,.0001);
                bool larger=zone.TryGetValue(BibleAbilityEffectKey.SanctuaryRadiusScale,out float scale);
                Assert.AreEqual(level>=5,larger);
                if (larger) Assert.AreEqual(level==10 ? 1.5f : 1.25f,scale);
                var grace=Read(33);
                Assert.AreEqual(level+7,grace.Duration,.0001);
                Assert.AreEqual(0,grace.ActiveAbilities.Count);
                var spirit=Read(35);
                Assert.AreEqual(30f,spirit.Duration);
                Assert.AreEqual(0f,spirit.Tick);
                Assert.AreEqual(45+5*level,Mathf.RoundToInt(100*spirit.DamageRatio));
                Assert.AreEqual(level>=5,spirit.HasEffect(BibleAbilityEffectKey.SpiritHoming));
                Assert.AreEqual(level==10,spirit.HasEffect(BibleAbilityEffectKey.SpiritExtraShot));
                var judgment=Read(36);
                Assert.AreEqual(3f,judgment.Duration);
                Assert.AreEqual(.5f,judgment.Tick);
                bool field=judgment.TryGetValue(BibleAbilityEffectKey.JudgmentFieldSeconds,out var lifetime);
                Assert.AreEqual(level>=5,field);
                if (field) Assert.AreEqual(level==10 ? 8 : 4,Mathf.RoundToInt(lifetime/judgment.Tick));
            }
        }
        [Test]
        public void GraceRestoresCurrentOpacity()
        {
            var go=new GameObject();
            try
            {
                var r=go.AddComponent<SpriteRenderer>();
                var visual=go.AddComponent<GraceVisual>();
                r.color=new Color(1,1,1,.8f);
                visual.SetGrace(true);
                Assert.AreEqual(.36f,r.color.a,.005f);
                visual.SetGrace(true);
                Assert.AreEqual(.36f,r.color.a,.005f);
                r.color=new Color(1,1,1,.6f);
                visual.SetGrace(false);
                Assert.AreEqual(.6f,r.color.a,.005f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif

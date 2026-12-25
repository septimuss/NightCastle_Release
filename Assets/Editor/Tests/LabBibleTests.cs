using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using static LabBiblePreviewBuilder;

public class LabBibleTests
{
    private static Preview Read(int level = 4, int souls = 40, int player = 10, int unit = 10, int skip = 0)
    {
        var data = new Dictionary<(int, int), Magic>();
        for (int i = 1; i <= 10; i++)
            if (i != skip) data[(25, i)] = new Magic { magicId = 25, level = i, magicType = EMagicType.holyray };
        return Build(25, level, player, souls, unit, data);
    }

    [TestCase(39, false)]
    [TestCase(40, true)]
    [TestCase(41, true)]
    public void CostBoundary(int souls, bool expected)
    {
        var p = Read(souls: souls);
        Assert.AreEqual(40, p.Cost);
        Assert.AreEqual(expected, p.CanUpgrade);
    }

    [Test]
    public void ValidateAgainOnYes()
    {
        var p = Read();
        Assert.True(CanConfirm(p, Read(souls: 100)));
        foreach (var changed in new[] { Read(player: 4), Read(souls: 39), Read(unit: 8),
            Read(level: 5, souls: 100), Read(skip: 4), Read(skip: 5), Read(level: 0), Read(level: 11) })
            Assert.False(CanConfirm(p, changed));
        Assert.AreEqual("TXT_LAB_MAX_LEVEL", Read(level: 10).Reason);
        Assert.IsNull(Read(level: 10).Next);
        Assert.AreEqual("LAB_INVALID_DATA", Read(level: 10, skip: 10).Reason);
        StringAssert.Contains("#FF8989", Change(-50, -55, "%"));
        StringAssert.Contains("#97ED9A", Change(0.6f, 0.5f, "s", true));
    }

    [TestCase(1, "BIBLE_UI_LOCKED", "BIBLE_UI_LOCKED")]
    [TestCase(4, "BIBLE_UI_NEXT", "BIBLE_UI_LOCKED")]
    [TestCase(5, "BIBLE_UI_ACTIVE", "BIBLE_UI_LOCKED")]
    [TestCase(9, "BIBLE_UI_ACTIVE", "BIBLE_UI_NEXT")]
    [TestCase(10, "LAB_REPLACED", "BIBLE_UI_ACTIVE")]
    public void Stages(int level, string five, string ten)
    {
        var rows = new Dictionary<(int, int), BibleAbilityDefinition>();
        Assert.IsEmpty(BibleAbilityResolver.GetMilestones(26, level, rows));
        rows[(26,10)] = new BibleAbilityDefinition(26,10,BibleAbilityEffectKey.InstantHealRatio,0.15f,"BIBLE_26_L10");
        Assert.AreEqual(10, BibleAbilityResolver.GetMilestones(26,level,rows).Single().UnlockLevel);
        rows[(26,5)] = new BibleAbilityDefinition(26,5,BibleAbilityEffectKey.InstantHealRatio,0.1f,"BIBLE_26_L5");
        var m = BibleAbilityResolver.GetMilestones(26,level,rows);
        Assert.AreEqual(five, BibleAbilityTextFormatter.LabState(m[0],level).key);
        Assert.AreEqual(ten, BibleAbilityTextFormatter.LabState(m[1],level).key);
        rows[(25,5)] = new BibleAbilityDefinition(25,5,BibleAbilityEffectKey.RayCleanse,1,"BIBLE_25_L5");
        rows[(25,10)] = new BibleAbilityDefinition(25,10,BibleAbilityEffectKey.RayWidthScale,1.25f,"BIBLE_25_L10");
        Assert.True(BibleAbilityResolver.GetMilestones(25,10,rows).All(x => x.IsActive));
    }

    [TestCase(0), TestCase(1), TestCase(5), TestCase(6), TestCase(9)]
    [TestCase(10), TestCase(11), TestCase(12), TestCase(16)]
    public void OwnedAndNavigation(int count)
    {
        var inventory = Enumerable.Range(0,count).Select(i => new Item { itemId=25+i*2, itemType=EItemType.bible })
            .ToDictionary(x => x.itemId);
        var source = inventory.Values.Reverse().ToList();
        source.Add(new Item { itemId=32, itemType=EItemType.bible });
        var items = LabBibleGridPanel.Owned(source,inventory);
        CollectionAssert.AreEqual(inventory.Keys.OrderBy(i=>i),items.Select(x=>x.itemId));
        var buttons = new List<Selectable>();
        try
        {
            foreach (var item in items) buttons.Add(new GameObject("Slot",typeof(Button)).GetComponent<Button>());
            GridSlotNavigator.BuildNavigation(buttons,5,true,true);
            foreach (var button in buttons) Assert.AreEqual(Navigation.Mode.Explicit,button.navigation.mode);
            if (count == 12)
            {
                Assert.AreSame(buttons[11],buttons[9].navigation.selectOnDown);
                Assert.AreSame(buttons[1],buttons[11].navigation.selectOnDown);
            }
        }
        finally
        {
            foreach(var b in buttons) Object.DestroyImmediate(b.gameObject);
        }
    }
}

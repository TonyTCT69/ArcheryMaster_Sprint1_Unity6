using NUnit.Framework;
using System;
using System.Collections;
using System.Reflection;

public sealed class ArenaSelectionTests
{
    [Test]
    public void CatalogIsValidSortedAndContainsDefaultArena()
    {
        Type catalog = Require("ArenaCatalog");
        Assert.IsTrue((bool)catalog.GetMethod("Validate").Invoke(null, new object[] { false }));
        IEnumerable definitions = (IEnumerable)catalog
            .GetMethod("GetOrderedDefinitions").Invoke(null, null);
        int previous = int.MinValue;
        int count = 0;
        foreach (object definition in definitions)
        {
            int order = (int)definition.GetType().GetField("displayOrder").GetValue(definition);
            Assert.GreaterOrEqual(order, previous);
            previous = order;
            count++;
        }
        Assert.Greater(count, 0);
        Assert.IsNotNull(catalog.GetMethod("Find").Invoke(null, new object[] { "forest" }));
    }

    [Test]
    public void MissingAndInvalidSelectionsMigrateToDefault()
    {
        Type saveType = Require("SaveData");
        Type catalog = Require("ArenaCatalog");
        object save = Activator.CreateInstance(saveType);
        FieldInfo selected = saveType.GetField("selectedArenaId");

        selected.SetValue(save, "");
        object migrated = catalog.GetMethod("ResolveAndRepair").Invoke(null, new[] { save });
        Assert.IsNotNull(migrated);
        Assert.AreEqual("forest", selected.GetValue(save));

        selected.SetValue(save, "unknown-arena");
        object repaired = catalog.GetMethod("ResolveAndRepair").Invoke(null, new[] { save });
        Assert.IsNotNull(repaired);
        Assert.AreEqual("forest", selected.GetValue(save));
    }

    [Test]
    public void ArmoryMainTabsPlaceArenasSecondWithoutChangingExistingNames()
    {
        Type controller = Require("CharacterEquipmentMenuController");
        Type tab = controller.GetNestedType("MainTab", BindingFlags.NonPublic);
        Assert.AreEqual(0, (int)Enum.Parse(tab, "Characters"));
        Assert.AreEqual(1, (int)Enum.Parse(tab, "Arenas"));
        Assert.AreEqual(2, (int)Enum.Parse(tab, "Crossbows"));
        Assert.AreEqual(3, (int)Enum.Parse(tab, "Bolts"));
        Assert.AreEqual(4, (int)Enum.Parse(tab, "Targets"));
    }

    private static Type Require(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(type, name);
        return type;
    }
}

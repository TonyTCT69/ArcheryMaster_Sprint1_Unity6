using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class CollectionRarityTests
{
    private Type rarityType;
    private Type itemType;
    private Type orderType;

    [SetUp]
    public void SetUp()
    {
        rarityType = RequireType("CollectionRarity");
        itemType = RequireType("CollectionItemData");
        orderType = RequireType("CollectionRarityOrder");
    }

    [Test]
    public void NumericValuesRemainSerializationCompatible()
    {
        Assert.AreEqual(0, Value("Common"));
        Assert.AreEqual(1, Value("Rare"));
        Assert.AreEqual(2, Value("Epic"));
        Assert.AreEqual(3, Value("Legendary"));
        Assert.AreEqual(4, Value("Mythic"));
        Assert.AreEqual(5, Value("Ancestral"));
        CollectionAssert.AllItemsAreUnique(Enum.GetValues(rarityType));
    }

    [Test]
    public void AncestralHasFrenchLabelAndResolvableStyle()
    {
        Type managerType = RequireType("CollectionManager");
        object ancestral = Enum.Parse(rarityType, "Ancestral");
        string label = (string)managerType.GetMethod("GetRarityLabel").Invoke(null, new[] { ancestral });
        object color = managerType.GetMethod("GetRarityColor").Invoke(null, new[] { ancestral });

        Assert.AreEqual("ANCESTRAL", label);
        Assert.IsNotNull(color);
    }

    [Test]
    public void OfficialOrderHandlesEveryRarityAndInvalidValues()
    {
        MethodInfo get = orderType.GetMethod("Get");
        string[] names = { "Common", "Rare", "Epic", "Legendary", "Mythic", "Ancestral" };
        for (int i = 0; i < names.Length; i++)
            Assert.AreEqual(i, get.Invoke(null, new[] { Enum.Parse(rarityType, names[i]) }));

        object invalid = Enum.ToObject(rarityType, 999);
        Assert.AreEqual(int.MaxValue, get.Invoke(null, new[] { invalid }));
    }

    [Test]
    public void DisplaySortingIsStableBidirectionalAndDoesNotMutateSource()
    {
        IList source = CreateList(
            Pair(40, "Mythic"), Pair(10, "Common"), Pair(51, "Ancestral"),
            Pair(21, "Rare"), Pair(31, "Legendary"), Pair(22, "Rare"), Pair(30, "Epic"));
        int[] original = Ids(source);

        IList ascending = Sort(source, false);
        IList descending = Sort(source, true);

        CollectionAssert.AreEqual(new[] { 10, 21, 22, 30, 31, 40, 51 }, Ids(ascending));
        CollectionAssert.AreEqual(new[] { 51, 40, 31, 30, 21, 22, 10 }, Ids(descending));
        CollectionAssert.AreEqual(original, Ids(source));
    }

    [Test]
    public void DisplaySortingSupportsNullEmptyAndSingleItemSources()
    {
        Assert.AreEqual(0, Sort(null, false).Count);
        Assert.AreEqual(0, Sort(CreateList(), false).Count);
        Assert.AreEqual(7, Ids(Sort(CreateList(Pair(7, "Epic")), false))[0]);
    }

    private int Value(string name)
    {
        return Convert.ToInt32(Enum.Parse(rarityType, name));
    }

    private object[] Pair(int id, string rarity)
    {
        return new object[] { id, rarity };
    }

    private IList CreateList(params object[][] entries)
    {
        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(itemType);
        IList list = (IList)Activator.CreateInstance(listType);
        ConstructorInfo constructor = itemType.GetConstructor(new[] {
            typeof(int), typeof(string), RequireType("CollectionCategory"), rarityType,
            typeof(int), typeof(int), typeof(string), RequireType("TargetType"), typeof(int) });
        Type categoryType = RequireType("CollectionCategory");
        Type targetType = RequireType("TargetType");
        foreach (object[] entry in entries)
        {
            list.Add(constructor.Invoke(new[] {
                entry[0], "Item " + entry[0], Enum.Parse(categoryType, "Bow"),
                Enum.Parse(rarityType, (string)entry[1]), 0, 1, string.Empty,
                Enum.Parse(targetType, "Fruit"), 0 }));
        }
        return list;
    }

    private IList Sort(IList source, bool descending)
    {
        return (IList)orderType.GetMethod("SortForDisplay").Invoke(null, new object[] { source, descending });
    }

    private int[] Ids(IList items)
    {
        int[] ids = new int[items.Count];
        FieldInfo id = itemType.GetField("Id");
        for (int i = 0; i < items.Count; i++)
            ids[i] = (int)id.GetValue(items[i]);
        return ids;
    }

    private static Type RequireType(string name)
    {
        Type result = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(result, "Missing runtime type: " + name);
        return result;
    }
}

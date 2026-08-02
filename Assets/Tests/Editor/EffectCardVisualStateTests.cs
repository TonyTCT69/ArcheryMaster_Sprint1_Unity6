using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class EffectCardVisualStateTests
{
    [Test]
    public void EffectCardPreviewUsesCurrentUnlockedState()
    {
        string sourcePath = Path.Combine(
            Application.dataPath,
            "Scripts/UI/EquipmentCollectionContentView.cs");
        string source = File.ReadAllText(sourcePath);

        StringAssert.Contains(
            "Resources.Load<Texture2D>(effect.icon), unlocked);",
            source);
        StringAssert.DoesNotContain(
            "Resources.Load<Texture2D>(effect.icon), false);",
            source);
    }
}

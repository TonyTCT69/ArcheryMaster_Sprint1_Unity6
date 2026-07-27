using NUnit.Framework;

public sealed class FullProgressResetTests
{
    [Test]
    public void ResetClearsProgressAndPreservesTechnicalSettings()
    {
        SaveData populated = new SaveData
        {
            playerRank = 80, playerXp = 4567, coins = 9999, bestScore = 12345,
            musicEnabled = false, soundEnabled = false, vibrationEnabled = false,
            screenShakeEnabled = false, weatherEffectsEnabled = false, qualityLevel = 1
        };
        populated.equipmentFragments.Add(
            new EquipmentFragmentEntry { equipmentId = "weapon_skin_crossbow_base", amount = 40 });
        populated.equipmentUpgrades.Add(
            new EquipmentUpgradeEntry { objectId = "weapon_skin_crossbow_base", upgradeLevel = 7 });

        SaveData fresh = SaveSystem.CreateFreshProgressSavePreservingSettings(populated);

        Assert.AreEqual(1, fresh.playerRank);
        Assert.AreEqual(0, fresh.playerXp);
        Assert.AreEqual(0, fresh.coins);
        Assert.AreEqual(0, fresh.bestScore);
        Assert.AreEqual(0, fresh.equipmentFragments.Count);
        Assert.AreEqual(1, EquipmentUpgradeSystem.GetLevel(
            fresh, "weapon_skin_crossbow_base"));
        Assert.IsFalse(fresh.musicEnabled);
        Assert.IsFalse(fresh.soundEnabled);
        Assert.IsFalse(fresh.vibrationEnabled);
        Assert.IsFalse(fresh.screenShakeEnabled);
        Assert.IsFalse(fresh.weatherEffectsEnabled);
        Assert.AreEqual(1, fresh.qualityLevel);
    }
}

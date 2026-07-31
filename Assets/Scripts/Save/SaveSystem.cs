using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class SaveSystem
{
    public static SaveData Load()
    {
        SaveData data = LoadLegacyPlayerPrefs();

        if (data == null)
            data = new SaveData();

        UniversalFragmentMigration.Migrate(data);
        data.SanitizeForV4();
        AchievementSystem.Synchronize(data);
        AchievementSystem.RepairClaimedRewardState(data);
        data.saveSchemaVersion = 3;
        data.lastSavedUtc = DateTime.UtcNow.ToString("o");

        // Persiste immédiatement la migration des anciens champs.
        SaveLegacyPlayerPrefs(data);
        return data;
    }

    public static void Save(SaveData data)
    {
        if (data == null)
            return;

        data.SanitizeForV4();
        data.saveSchemaVersion = 3;
        data.lastSavedUtc = DateTime.UtcNow.ToString("o");

        SaveLegacyPlayerPrefs(data);
    }

    public static void SaveEquippedEffectId(string effectId)
    {
        PlayerPrefs.SetString(
            EquippedEffectIdKey,
            string.IsNullOrEmpty(effectId)
                ? ProjectileEffectSelection.NoneId
                : effectId);
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        ResetAllProgress(Load());
    }

    public static SaveData ResetAllProgress(SaveData current)
    {
        SaveData fresh = CreateFreshProgressSavePreservingSettings(current);
        ResetLegacyPlayerPrefs();
        Save(fresh);
        return fresh;
    }

    public static SaveData CreateFreshProgressSavePreservingSettings(SaveData current)
    {
        SaveData fresh = new SaveData();
        if (current != null)
        {
            fresh.musicEnabled = current.musicEnabled;
            fresh.soundEnabled = current.soundEnabled;
            fresh.vibrationEnabled = current.vibrationEnabled;
            fresh.screenShakeEnabled = current.screenShakeEnabled;
            fresh.weatherEffectsEnabled = current.weatherEffectsEnabled;
            fresh.qualityLevel = current.qualityLevel;
            fresh.leaderboardConsentAccepted = current.leaderboardConsentAccepted;
        }
        fresh.SanitizeForV4();
        return fresh;
    }

    private const string BestScoreKey = "ARCHERY_MASTER_BEST_SCORE";
    public const string PendingLeaderboardBestScoreKey = "ARCHERY_MASTER_PENDING_LEADERBOARD_BEST_SCORE";
    public const string LastSubmittedLeaderboardBestScoreKey = "ARCHERY_MASTER_LAST_SUBMITTED_LEADERBOARD_BEST_SCORE";
    public const string LeaderboardConsentAcceptedKey = "ARCHERY_MASTER_LEADERBOARD_CONSENT_ACCEPTED";
    private const string HighestLevelKey = "ARCHERY_MASTER_HIGHEST_LEVEL";
    private const string BestComboKey = "ARCHERY_MASTER_BEST_COMBO";
    private const string CoinsKey = "ARCHERY_MASTER_COINS";
    private const string MusicEnabledKey = "ARCHERY_MASTER_MUSIC_ENABLED";
    private const string SoundEnabledKey = "ARCHERY_MASTER_SOUND_ENABLED";
    private const string VibrationEnabledKey = "ARCHERY_MASTER_VIBRATION_ENABLED";
    private const string ScreenShakeEnabledKey = "ARCHERY_MASTER_SCREEN_SHAKE_ENABLED";
    private const string SelectedBowKey = "ARCHERY_MASTER_SELECTED_BOW";
    private const string UnlockedBowsMaskKey = "ARCHERY_MASTER_UNLOCKED_BOWS_MASK";

    private const string TotalGamesKey = "ARCHERY_MASTER_TOTAL_GAMES";
    private const string TotalShotsKey = "ARCHERY_MASTER_TOTAL_SHOTS";
    private const string TotalHitsKey = "ARCHERY_MASTER_TOTAL_HITS";
    private const string TotalMissesKey = "ARCHERY_MASTER_TOTAL_MISSES";
    private const string TotalFruitsHitKey =
        "ARCHERY_MASTER_TOTAL_FRUITS_HIT";
    private const string TotalVegetablesHitKey =
        "ARCHERY_MASTER_TOTAL_VEGETABLES_HIT";
    private const string TotalVictimHitsKey =
        "ARCHERY_MASTER_TOTAL_VICTIM_HITS";
    private const string TotalPlayTimeSecondsKey =
        "ARCHERY_MASTER_TOTAL_PLAY_TIME_SECONDS";
    private const string PerfectHitsKey = "ARCHERY_MASTER_PERFECT_HITS";
    private const string AchievementsMaskKey = "ARCHERY_MASTER_ACHIEVEMENTS_MASK";
    private const string WeatherEffectsEnabledKey =
        "ARCHERY_MASTER_WEATHER_EFFECTS_ENABLED";

    private const string DailyQuestDateKey =
        "ARCHERY_MASTER_DAILY_QUEST_DATE";
    private const string DailyGamesKey =
        "ARCHERY_MASTER_DAILY_GAMES";
    private const string DailyHitsKey =
        "ARCHERY_MASTER_DAILY_HITS";
    private const string DailyPerfectHitsKey =
        "ARCHERY_MASTER_DAILY_PERFECT_HITS";
    private const string DailyBestComboKey =
        "ARCHERY_MASTER_DAILY_BEST_COMBO";
    private const string DailyClaimedMaskKey =
        "ARCHERY_MASTER_DAILY_CLAIMED_MASK";

    private const string TutorialCompletedKey =
        "ARCHERY_MASTER_TUTORIAL_COMPLETED";

    private const string TotalStarsKey =
        "ARCHERY_MASTER_TOTAL_STARS";
    private const string CompletedRoundsKey =
        "ARCHERY_MASTER_COMPLETED_ROUNDS";
    private const string QualityLevelKey =
        "ARCHERY_MASTER_QUALITY_LEVEL";
    private const string SelectedWorldKey =
        "ARCHERY_MASTER_SELECTED_WORLD";
    private const string UnlockedWorldsMaskKey =
        "ARCHERY_MASTER_UNLOCKED_WORLDS_MASK";
    public const string SelectedArenaIdKey =
        "ARCHERY_MASTER_SELECTED_ARENA_ID";

    private const string PlayerXpKey =
        "ARCHERY_MASTER_PLAYER_XP";
    private const string PlayerRankKey =
        "ARCHERY_MASTER_PLAYER_RANK";
    private const string PlayerDisplayNameKey =
        "ARCHERY_MASTER_PLAYER_DISPLAY_NAME";
    private const string TotalEarnedExperienceKey =
        "ARCHERY_MASTER_TOTAL_EARNED_EXPERIENCE";
    private const string ChestsOpenedKey =
        "ARCHERY_MASTER_CHESTS_OPENED";

    private const string LastLoginRewardDateKey =
        "ARCHERY_MASTER_LAST_LOGIN_REWARD_DATE";
    private const string LoginStreakKey =
        "ARCHERY_MASTER_LOGIN_STREAK";
    private const string LoginRewardsClaimedKey =
        "ARCHERY_MASTER_LOGIN_REWARDS_CLAIMED";

    private const string BossesDefeatedKey =
        "ARCHERY_MASTER_BOSSES_DEFEATED";
    private const string BestBossLevelKey =
        "ARCHERY_MASTER_BEST_BOSS_LEVEL";

    private const string SelectedArcherSkinKey =
        "ARCHERY_MASTER_SELECTED_ARCHER_SKIN";
    private const string UnlockedArcherSkinsMaskKey =
        "ARCHERY_MASTER_UNLOCKED_ARCHER_SKINS_MASK";
    private const string SelectedAvatarIdKey =
        "ARCHERY_MASTER_SELECTED_AVATAR_ID";

    private const string SelectedArrowKey =
        "ARCHERY_MASTER_SELECTED_ARROW";
    private const string UnlockedArrowsMaskKey =
        "ARCHERY_MASTER_UNLOCKED_ARROWS_MASK";

    private const string SelectedEffectKey =
        "ARCHERY_MASTER_SELECTED_EFFECT";
    private const string UnlockedEffectsMaskKey =
        "ARCHERY_MASTER_UNLOCKED_EFFECTS_MASK";
    private const string EffectDataMigrationVersionKey =
        "ARCHERY_MASTER_EFFECT_DATA_MIGRATION_VERSION";
    public const string EquippedEffectIdKey = "equippedEffectId";
    private const string EquippedArrowIdKey = "equippedArrowId";

    // Anciennes clés éventuellement présentes dans des builds précédents.
    private const string LegacySelectedFruitKey =
        "ARCHERY_MASTER_SELECTED_FRUIT";
    private const string LegacyUnlockedFruitsMaskKey =
        "ARCHERY_MASTER_UNLOCKED_FRUITS_MASK";

    private const string SelectedTargetModeKey =
        "ARCHERY_MASTER_SELECTED_TARGET_MODE";
    private const string SelectedTargetKey =
        "ARCHERY_MASTER_SELECTED_TARGET";
    private const string UnlockedTargetsMaskKey =
        "ARCHERY_MASTER_UNLOCKED_TARGETS_MASK";

    private const string PowerUpgradeLevelKey =
        "ARCHERY_MASTER_POWER_UPGRADE_LEVEL";
    private const string StabilityUpgradeLevelKey =
        "ARCHERY_MASTER_STABILITY_UPGRADE_LEVEL";
    private const string FortuneUpgradeLevelKey =
        "ARCHERY_MASTER_FORTUNE_UPGRADE_LEVEL";
    private const string MissionsDailyDateKey = "ARCHERY_MASTER_MISSIONS_DAILY_DATE";
    private const string MissionsWeeklyKeyKey = "ARCHERY_MASTER_MISSIONS_WEEKLY_KEY";
    private const string MissionsDailyFruitsKey = "ARCHERY_MASTER_MISSIONS_DAILY_FRUITS";
    private const string MissionsDailyPerfectsKey = "ARCHERY_MASTER_MISSIONS_DAILY_PERFECTS";
    private const string MissionsDailyBossesKey = "ARCHERY_MASTER_MISSIONS_DAILY_BOSSES";
    private const string MissionsDailyGamesKey = "ARCHERY_MASTER_MISSIONS_DAILY_GAMES";
    private const string MissionsDailyClaimedMaskKey = "ARCHERY_MASTER_MISSIONS_DAILY_CLAIMED";
    private const string MissionsWeeklyFruitsKey = "ARCHERY_MASTER_MISSIONS_WEEKLY_FRUITS";
    private const string MissionsWeeklyPerfectsKey = "ARCHERY_MASTER_MISSIONS_WEEKLY_PERFECTS";
    private const string MissionsWeeklyBossesKey = "ARCHERY_MASTER_MISSIONS_WEEKLY_BOSSES";
    private const string MissionsWeeklyGamesKey = "ARCHERY_MASTER_MISSIONS_WEEKLY_GAMES";
    private const string MissionsWeeklyClaimedMaskKey = "ARCHERY_MASTER_MISSIONS_WEEKLY_CLAIMED";
    private const string MissionsCompletedTotalKey = "ARCHERY_MASTER_MISSIONS_COMPLETED_TOTAL";

    private const string AchievementsClaimedV2Key =
        "ARCHERY_MASTER_ACHIEVEMENTS_CLAIMED_V2";
    private const string AchievementsRewardsClaimedKey =
        "ARCHERY_MASTER_ACHIEVEMENTS_REWARDS_CLAIMED";

    private const string BronzeChestsKey = "ARCHERY_MASTER_BRONZE_CHESTS";
    private const string SilverChestsKey = "ARCHERY_MASTER_SILVER_CHESTS";
    private const string GoldChestsKey = "ARCHERY_MASTER_GOLD_CHESTS";
    private const string LegendaryChestsKey = "ARCHERY_MASTER_LEGENDARY_CHESTS";
    private const string BronzeKeysKey = "ARCHERY_MASTER_BRONZE_KEYS";
    private const string SilverKeysKey = "ARCHERY_MASTER_SILVER_KEYS";
    private const string GoldKeysKey = "ARCHERY_MASTER_GOLD_KEYS";
    private const string LegendaryKeysKey = "ARCHERY_MASTER_LEGENDARY_KEYS";
    private const string TotalChestsOpenedV2Key = "ARCHERY_MASTER_TOTAL_CHESTS_OPENED_V2";
    private const string BestChestRarityKey = "ARCHERY_MASTER_BEST_CHEST_RARITY";

    private const string DuelTrophiesV2Key =
        "ARCHERY_MASTER_DUEL_TROPHIES_V2";
    private const string DuelWinsV2Key =
        "ARCHERY_MASTER_DUEL_WINS_V2";
    private const string DuelLossesV2Key =
        "ARCHERY_MASTER_DUEL_LOSSES_V2";
    private const string DuelMatchesV2Key =
        "ARCHERY_MASTER_DUEL_MATCHES_V2";
    private const string DuelBestWinStreakV2Key =
        "ARCHERY_MASTER_DUEL_BEST_STREAK_V2";
    private const string DuelCurrentWinStreakV2Key =
        "ARCHERY_MASTER_DUEL_CURRENT_STREAK_V2";
    private const string DuelDamageDealtV2Key =
        "ARCHERY_MASTER_DUEL_DAMAGE_V2";

    private const string CosmeticProgressionRewardsMaskKey =
        "ARCHERY_MASTER_COSMETIC_PROGRESSION_REWARDS_MASK";
    private const string CosmeticMissionRewardsMaskKey =
        "ARCHERY_MASTER_COSMETIC_MISSION_REWARDS_MASK";
    private const string CosmeticAchievementRewardsMaskKey =
        "ARCHERY_MASTER_COSMETIC_ACHIEVEMENT_REWARDS_MASK";
    private const string PendingCosmeticRewardsKey =
        "ARCHERY_MASTER_PENDING_COSMETIC_REWARDS";
    private const string CosmeticDuplicateCompensationTotalKey =
        "ARCHERY_MASTER_COSMETIC_DUPLICATE_COMPENSATION_TOTAL";
    private const string AchievementRewardStateKey =
        "ARCHERY_MASTER_ACHIEVEMENT_REWARD_STATE";

    [Serializable]
    private sealed class AchievementRewardState
    {
        public List<AchievementProgressData> progress = new List<AchievementProgressData>();
        public List<string> titles = new List<string>();
        public string selectedTitle = "";
        public List<string> avatars = new List<string>();
        public List<string> bowSkins = new List<string>();
        public List<string> arrowSkins = new List<string>();
        public List<string> weaponSkins = new List<string>();
        public List<string> projectileSkins = new List<string>();
        public string selectedWeapon = "";
        public string selectedWeaponSkin = "";
        public string selectedProjectile = "";
        public string selectedProjectileSkin = "";
        public string equippedBow = "";
        public string selectedBow = "bow_common";
        public string selectedArrow = "arrow_common";
        public string lastBow = "bow_common";
        public string lastArrow = "arrow_common";
        public List<string> unlockedBows = new List<string>();
        public List<string> unlockedArrows = new List<string>();
        public List<TargetHitCountData> targetHits = new List<TargetHitCountData>();
        public int equipmentVersion;
        public int equipmentFamilyMigrationVersion;
        public int singleArrowMigrationVersion;
        public int singleEquippedBowMigrationVersion;
        public bool goldTargets;
        public bool goldVial;
        public List<string> specialGoldTargets = new List<string>();
        public List<TargetHitCountData> goldFruitHits = new List<TargetHitCountData>();
        public long goldTargetsHit;
        public long goldHealingVialsHit;
        public List<EquipmentFragmentEntry> equipmentFragments = new List<EquipmentFragmentEntry>();
        public List<EquipmentUpgradeEntry> equipmentUpgrades = new List<EquipmentUpgradeEntry>();
        public List<ArrowProgressionEntry> arrowProgression =
            new List<ArrowProgressionEntry>();
        public List<string> unlockedEffectIds = new List<string>();
        public int effectFragments;
        public int bowFragments;
        public int arrowFragments;
        public int migration_universal_bow_fragments_v1;
        public int migration_universal_arrow_fragments_v1;
        public int fragmentGamesWithoutReward;
        public int lastFragmentRewardRunNumber = -1;
        public string lastFragmentEquipmentId = "";
        public int lastFragmentEquipmentType;
        public int lastFragmentAmount;
        public int lastFragmentResultingAmount;
        public int lastFragmentRequiredAmount;
        public List<EquipmentFragmentReward> lastFragmentRewards =
            new List<EquipmentFragmentReward>();
    }

    private static SaveData LoadLegacyPlayerPrefs()
    {
        SaveData data = new SaveData
        {
            bestScore = PlayerPrefs.GetInt(BestScoreKey, 0),
            pendingLeaderboardBestScore = PlayerPrefs.GetInt(PendingLeaderboardBestScoreKey, 0),
            lastSubmittedLeaderboardBestScore = PlayerPrefs.GetInt(LastSubmittedLeaderboardBestScoreKey, 0),
            leaderboardConsentAccepted = PlayerPrefs.GetInt(LeaderboardConsentAcceptedKey, 0) == 1,
            highestLevel = PlayerPrefs.GetInt(HighestLevelKey, 1),
            bestCombo = PlayerPrefs.GetInt(BestComboKey, 0),
            coins = PlayerPrefs.GetInt(CoinsKey, 0),
            musicEnabled = PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1,
            soundEnabled = PlayerPrefs.GetInt(SoundEnabledKey, 1) == 1,
            vibrationEnabled = PlayerPrefs.GetInt(VibrationEnabledKey, 1) == 1,
            screenShakeEnabled = PlayerPrefs.GetInt(ScreenShakeEnabledKey, 1) == 1,
            selectedBow = PlayerPrefs.GetInt(SelectedBowKey, 0),
            unlockedBowsMask = PlayerPrefs.GetInt(UnlockedBowsMaskKey, 1),

            totalGames = PlayerPrefs.GetInt(TotalGamesKey, 0),
            totalShots = PlayerPrefs.GetInt(TotalShotsKey, 0),
            totalHits = PlayerPrefs.GetInt(TotalHitsKey, 0),
            totalMisses = PlayerPrefs.GetInt(TotalMissesKey, 0),
            totalFruitsHit = ReadNonNegativeLong(TotalFruitsHitKey),
            totalVegetablesHit =
                ReadNonNegativeLong(TotalVegetablesHitKey),
            totalVictimHits =
                ReadNonNegativeLong(TotalVictimHitsKey),
            totalPlayTimeSeconds = ReadNonNegativeDouble(
                TotalPlayTimeSecondsKey),
            perfectHits = PlayerPrefs.GetInt(PerfectHitsKey, 0),
            achievementsMask = PlayerPrefs.GetInt(AchievementsMaskKey, 0),
            weatherEffectsEnabled =
                PlayerPrefs.GetInt(WeatherEffectsEnabledKey, 1) == 1,

            dailyQuestDate =
                PlayerPrefs.GetString(DailyQuestDateKey, ""),
            dailyGames =
                PlayerPrefs.GetInt(DailyGamesKey, 0),
            dailyHits =
                PlayerPrefs.GetInt(DailyHitsKey, 0),
            dailyPerfectHits =
                PlayerPrefs.GetInt(DailyPerfectHitsKey, 0),
            dailyBestCombo =
                PlayerPrefs.GetInt(DailyBestComboKey, 0),
            dailyClaimedMask =
                PlayerPrefs.GetInt(DailyClaimedMaskKey, 0),

            tutorialCompleted =
                PlayerPrefs.GetInt(TutorialCompletedKey, 0) == 1,

            totalStars =
                PlayerPrefs.GetInt(TotalStarsKey, 0),
            completedRounds =
                PlayerPrefs.GetInt(CompletedRoundsKey, 0),
            qualityLevel =
                PlayerPrefs.GetInt(QualityLevelKey, 2),
            selectedWorld =
                PlayerPrefs.GetInt(SelectedWorldKey, 0),
            unlockedWorldsMask =
                PlayerPrefs.GetInt(UnlockedWorldsMaskKey, 1),
            equippedArenaId = PlayerPrefs.GetString(
                SelectedArenaIdKey, ArenaCatalog.DefaultArenaId),
            selectedArenaId = PlayerPrefs.GetString(
                SelectedArenaIdKey, ArenaCatalog.DefaultArenaId),

            playerXp =
                PlayerPrefs.GetInt(PlayerXpKey, 0),
            playerRank =
                PlayerPrefs.GetInt(PlayerRankKey, 1),
            playerDisplayName =
                PlayerPrefs.GetString(PlayerDisplayNameKey, "Joueur"),
            totalEarnedExperience = ReadNonNegativeLong(
                TotalEarnedExperienceKey),
            chestsOpened =
                PlayerPrefs.GetInt(ChestsOpenedKey, 0),

            lastLoginRewardDate =
                PlayerPrefs.GetString(LastLoginRewardDateKey, ""),
            loginStreak =
                PlayerPrefs.GetInt(LoginStreakKey, 0),
            loginRewardsClaimed =
                PlayerPrefs.GetInt(LoginRewardsClaimedKey, 0),

            bossesDefeated =
                PlayerPrefs.GetInt(BossesDefeatedKey, 0),
            bestBossLevel =
                PlayerPrefs.GetInt(BestBossLevelKey, 0),

            selectedArcherSkin =
                PlayerPrefs.GetInt(SelectedArcherSkinKey, 0),
            unlockedArcherSkinsMask =
                PlayerPrefs.GetInt(UnlockedArcherSkinsMaskKey, 1),
            selectedAvatarId =
                PlayerPrefs.GetInt(SelectedAvatarIdKey, -1),

            selectedArrow =
                PlayerPrefs.GetInt(SelectedArrowKey, 0),
            unlockedArrowsMask =
                PlayerPrefs.GetInt(UnlockedArrowsMaskKey, 1),

            selectedEffect =
                PlayerPrefs.GetInt(
                    SelectedEffectKey,
                    PlayerPrefs.GetInt(LegacySelectedFruitKey, 0)
                ),
            equippedEffectId =
                PlayerPrefs.GetString(
                    EquippedEffectIdKey,
                    ProjectileEffectSelection.NoneId
                ),
            equippedArrowId =
                PlayerPrefs.GetString(
                    EquippedArrowIdKey,
                    EquipmentCustomization.ArrowBaseSkinId
                ),
            unlockedEffectsMask =
                PlayerPrefs.GetInt(
                    UnlockedEffectsMaskKey,
                    PlayerPrefs.GetInt(LegacyUnlockedFruitsMaskKey, 1)
                ),
            effectDataMigrationVersion =
                PlayerPrefs.GetInt(
                    EffectDataMigrationVersionKey,
                    0
                ),
            selectedFruit =
                PlayerPrefs.GetInt(LegacySelectedFruitKey, 0),
            unlockedFruitsMask =
                PlayerPrefs.GetInt(LegacyUnlockedFruitsMaskKey, 1),
            selectedTargetMode =
                PlayerPrefs.GetInt(SelectedTargetModeKey, 0),
            selectedTarget =
                PlayerPrefs.GetInt(SelectedTargetKey, 0),
            unlockedTargetsMask =
                PlayerPrefs.GetInt(UnlockedTargetsMaskKey, 15),

            powerUpgradeLevel =
                PlayerPrefs.GetInt(PowerUpgradeLevelKey, 0),
            stabilityUpgradeLevel =
                PlayerPrefs.GetInt(StabilityUpgradeLevelKey, 0),
            fortuneUpgradeLevel = PlayerPrefs.GetInt(FortuneUpgradeLevelKey, 0),
            missionsDailyDate = PlayerPrefs.GetString(MissionsDailyDateKey, ""),
            missionsWeeklyKey = PlayerPrefs.GetString(MissionsWeeklyKeyKey, ""),
            missionsDailyFruits = PlayerPrefs.GetInt(MissionsDailyFruitsKey, 0),
            missionsDailyPerfects = PlayerPrefs.GetInt(MissionsDailyPerfectsKey, 0),
            missionsDailyBosses = PlayerPrefs.GetInt(MissionsDailyBossesKey, 0),
            missionsDailyGames = PlayerPrefs.GetInt(MissionsDailyGamesKey, 0),
            missionsDailyClaimedMask = PlayerPrefs.GetInt(MissionsDailyClaimedMaskKey, 0),
            missionsWeeklyFruits = PlayerPrefs.GetInt(MissionsWeeklyFruitsKey, 0),
            missionsWeeklyPerfects = PlayerPrefs.GetInt(MissionsWeeklyPerfectsKey, 0),
            missionsWeeklyBosses = PlayerPrefs.GetInt(MissionsWeeklyBossesKey, 0),
            missionsWeeklyGames = PlayerPrefs.GetInt(MissionsWeeklyGamesKey, 0),
            missionsWeeklyClaimedMask = PlayerPrefs.GetInt(MissionsWeeklyClaimedMaskKey, 0),
            missionsCompletedTotal = PlayerPrefs.GetInt(MissionsCompletedTotalKey, 0),
            achievementsClaimedV2 = PlayerPrefs.GetString(AchievementsClaimedV2Key, "0"),
            achievementsRewardsClaimed = PlayerPrefs.GetInt(AchievementsRewardsClaimedKey, 0),

            bronzeChests = PlayerPrefs.GetInt(BronzeChestsKey, 1),
            silverChests = PlayerPrefs.GetInt(SilverChestsKey, 0),
            goldChests = PlayerPrefs.GetInt(GoldChestsKey, 0),
            legendaryChests = PlayerPrefs.GetInt(LegendaryChestsKey, 0),

            bronzeKeys = PlayerPrefs.GetInt(BronzeKeysKey, 1),
            silverKeys = PlayerPrefs.GetInt(SilverKeysKey, 0),
            goldKeys = PlayerPrefs.GetInt(GoldKeysKey, 0),
            legendaryKeys = PlayerPrefs.GetInt(LegendaryKeysKey, 0),

            totalChestsOpenedV2 = PlayerPrefs.GetInt(TotalChestsOpenedV2Key, 0),
            bestChestRarity = PlayerPrefs.GetInt(BestChestRarityKey, 0),

            duelTrophiesV2 =
                PlayerPrefs.GetInt(DuelTrophiesV2Key, 0),
            duelWinsV2 =
                PlayerPrefs.GetInt(DuelWinsV2Key, 0),
            duelLossesV2 =
                PlayerPrefs.GetInt(DuelLossesV2Key, 0),
            duelMatchesV2 =
                PlayerPrefs.GetInt(DuelMatchesV2Key, 0),
            duelBestWinStreakV2 =
                PlayerPrefs.GetInt(DuelBestWinStreakV2Key, 0),
            duelCurrentWinStreakV2 =
                PlayerPrefs.GetInt(DuelCurrentWinStreakV2Key, 0),
            duelDamageDealtV2 =
                PlayerPrefs.GetInt(DuelDamageDealtV2Key, 0),

            cosmeticProgressionRewardsMask =
                PlayerPrefs.GetInt(
                    CosmeticProgressionRewardsMaskKey,
                    0
                ),
            cosmeticMissionRewardsMask =
                PlayerPrefs.GetInt(
                    CosmeticMissionRewardsMaskKey,
                    0
                ),
            cosmeticAchievementRewardsMask =
                PlayerPrefs.GetString(
                    CosmeticAchievementRewardsMaskKey,
                    "0"
                ),
            pendingCosmeticRewards =
                PlayerPrefs.GetString(
                    PendingCosmeticRewardsKey,
                    ""
                ),
            cosmeticDuplicateCompensationTotal =
                PlayerPrefs.GetInt(
                    CosmeticDuplicateCompensationTotalKey,
                    0
                )
        };
        LoadAchievementRewardState(data);
        if (!PlayerPrefs.HasKey(EquippedEffectIdKey))
            data.equippedEffectId = LegacyEffectId(data.selectedEffect);
        return data;
    }

    private static string LegacyEffectId(int selectedEffect)
    {
        switch (selectedEffect)
        {
            case 1: return "effect_hunt";
            case 2: return "effect_royal";
            case 3: return "effect_dragon";
            case 4: return "effect_phoenix";
            case 5: return "effect_divine";
            default: return ProjectileEffectSelection.NoneId;
        }
    }

    private static void SaveLegacyPlayerPrefs(SaveData data)
    {
        if (data == null)
            return;

        PlayerPrefs.SetInt(BestScoreKey, data.bestScore);
        PlayerPrefs.SetInt(PendingLeaderboardBestScoreKey, data.pendingLeaderboardBestScore);
        PlayerPrefs.SetInt(LastSubmittedLeaderboardBestScoreKey, data.lastSubmittedLeaderboardBestScore);
        PlayerPrefs.SetInt(LeaderboardConsentAcceptedKey, data.leaderboardConsentAccepted ? 1 : 0);
        PlayerPrefs.SetInt(HighestLevelKey, data.highestLevel);
        PlayerPrefs.SetInt(BestComboKey, data.bestCombo);
        PlayerPrefs.SetInt(CoinsKey, data.coins);
        PlayerPrefs.SetInt(MusicEnabledKey, data.musicEnabled ? 1 : 0);
        PlayerPrefs.SetInt(SoundEnabledKey, data.soundEnabled ? 1 : 0);
        PlayerPrefs.SetInt(VibrationEnabledKey, data.vibrationEnabled ? 1 : 0);
        PlayerPrefs.SetInt(ScreenShakeEnabledKey, data.screenShakeEnabled ? 1 : 0);
        PlayerPrefs.SetInt(SelectedBowKey, data.selectedBow);
        PlayerPrefs.SetInt(UnlockedBowsMaskKey, data.unlockedBowsMask);

        PlayerPrefs.SetInt(TotalGamesKey, data.totalGames);
        PlayerPrefs.SetInt(TotalShotsKey, data.totalShots);
        PlayerPrefs.SetInt(TotalHitsKey, data.totalHits);
        PlayerPrefs.SetInt(TotalMissesKey, data.totalMisses);
        PlayerPrefs.SetString(
            TotalFruitsHitKey,
            data.totalFruitsHit.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(
            TotalVegetablesHitKey,
            data.totalVegetablesHit.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(
            TotalVictimHitsKey,
            data.totalVictimHits.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(
            TotalPlayTimeSecondsKey,
            data.totalPlayTimeSeconds.ToString("R", CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(PerfectHitsKey, data.perfectHits);
        PlayerPrefs.SetInt(AchievementsMaskKey, data.achievementsMask);
        PlayerPrefs.SetInt(
            WeatherEffectsEnabledKey,
            data.weatherEffectsEnabled ? 1 : 0
        );

        PlayerPrefs.SetString(
            DailyQuestDateKey,
            data.dailyQuestDate ?? ""
        );
        PlayerPrefs.SetInt(DailyGamesKey, data.dailyGames);
        PlayerPrefs.SetInt(DailyHitsKey, data.dailyHits);
        PlayerPrefs.SetInt(DailyPerfectHitsKey, data.dailyPerfectHits);
        PlayerPrefs.SetInt(DailyBestComboKey, data.dailyBestCombo);
        PlayerPrefs.SetInt(DailyClaimedMaskKey, data.dailyClaimedMask);
        PlayerPrefs.SetInt(
            TutorialCompletedKey,
            data.tutorialCompleted ? 1 : 0
        );

        PlayerPrefs.SetInt(TotalStarsKey, data.totalStars);
        PlayerPrefs.SetInt(CompletedRoundsKey, data.completedRounds);
        PlayerPrefs.SetInt(QualityLevelKey, data.qualityLevel);
        PlayerPrefs.SetInt(SelectedWorldKey, data.selectedWorld);
        PlayerPrefs.SetInt(UnlockedWorldsMaskKey, data.unlockedWorldsMask);
        PlayerPrefs.SetString(
            SelectedArenaIdKey,
            ArenaCatalog.ResolveAndRepair(data) != null
                ? data.equippedArenaId
                : ArenaCatalog.DefaultArenaId);
        PlayerPrefs.SetInt(PlayerXpKey, data.playerXp);
        PlayerPrefs.SetInt(PlayerRankKey, data.playerRank);
        PlayerPrefs.SetString(PlayerDisplayNameKey, data.playerDisplayName ?? "Joueur");
        PlayerPrefs.SetString(
            TotalEarnedExperienceKey,
            data.totalEarnedExperience.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(ChestsOpenedKey, data.chestsOpened);

        PlayerPrefs.SetString(
            LastLoginRewardDateKey,
            data.lastLoginRewardDate ?? ""
        );
        PlayerPrefs.SetInt(LoginStreakKey, data.loginStreak);
        PlayerPrefs.SetInt(
            LoginRewardsClaimedKey,
            data.loginRewardsClaimed
        );

        PlayerPrefs.SetInt(BossesDefeatedKey, data.bossesDefeated);
        PlayerPrefs.SetInt(BestBossLevelKey, data.bestBossLevel);
        PlayerPrefs.SetInt(
            SelectedArcherSkinKey,
            data.selectedArcherSkin
        );
        PlayerPrefs.SetInt(
            UnlockedArcherSkinsMaskKey,
            data.unlockedArcherSkinsMask
        );
        PlayerPrefs.SetInt(SelectedAvatarIdKey, data.selectedAvatarId);

        PlayerPrefs.SetInt(SelectedArrowKey, data.selectedArrow);
        PlayerPrefs.SetInt(
            UnlockedArrowsMaskKey,
            data.unlockedArrowsMask
        );

        PlayerPrefs.SetInt(SelectedEffectKey, data.selectedEffect);
        PlayerPrefs.SetString(EquippedEffectIdKey, data.equippedEffectId);
        PlayerPrefs.SetString(EquippedArrowIdKey, data.equippedArrowId);
        PlayerPrefs.SetInt(
            UnlockedEffectsMaskKey,
            data.unlockedEffectsMask
        );
        PlayerPrefs.SetInt(
            EffectDataMigrationVersionKey,
            data.effectDataMigrationVersion
        );

        // Miroir temporaire pour permettre un retour vers un ancien build
        // sans perdre les effets déjà acquis.
        PlayerPrefs.SetInt(LegacySelectedFruitKey, data.selectedEffect);
        PlayerPrefs.SetInt(
            LegacyUnlockedFruitsMaskKey,
            data.unlockedEffectsMask
        );
        PlayerPrefs.SetInt(SelectedTargetModeKey, data.selectedTargetMode);
        PlayerPrefs.SetInt(SelectedTargetKey, data.selectedTarget);
        PlayerPrefs.SetInt(UnlockedTargetsMaskKey, data.unlockedTargetsMask);

        PlayerPrefs.SetInt(
            PowerUpgradeLevelKey,
            data.powerUpgradeLevel
        );
        PlayerPrefs.SetInt(
            StabilityUpgradeLevelKey,
            data.stabilityUpgradeLevel
        );
        PlayerPrefs.SetInt(FortuneUpgradeLevelKey, data.fortuneUpgradeLevel);
        PlayerPrefs.SetString(MissionsDailyDateKey, data.missionsDailyDate ?? "");
        PlayerPrefs.SetString(MissionsWeeklyKeyKey, data.missionsWeeklyKey ?? "");
        PlayerPrefs.SetInt(MissionsDailyFruitsKey, data.missionsDailyFruits);
        PlayerPrefs.SetInt(MissionsDailyPerfectsKey, data.missionsDailyPerfects);
        PlayerPrefs.SetInt(MissionsDailyBossesKey, data.missionsDailyBosses);
        PlayerPrefs.SetInt(MissionsDailyGamesKey, data.missionsDailyGames);
        PlayerPrefs.SetInt(MissionsDailyClaimedMaskKey, data.missionsDailyClaimedMask);
        PlayerPrefs.SetInt(MissionsWeeklyFruitsKey, data.missionsWeeklyFruits);
        PlayerPrefs.SetInt(MissionsWeeklyPerfectsKey, data.missionsWeeklyPerfects);
        PlayerPrefs.SetInt(MissionsWeeklyBossesKey, data.missionsWeeklyBosses);
        PlayerPrefs.SetInt(MissionsWeeklyGamesKey, data.missionsWeeklyGames);
        PlayerPrefs.SetInt(MissionsWeeklyClaimedMaskKey, data.missionsWeeklyClaimedMask);
        PlayerPrefs.SetInt(MissionsCompletedTotalKey, data.missionsCompletedTotal);
        PlayerPrefs.SetString(AchievementsClaimedV2Key, data.achievementsClaimedV2 ?? "0");
        PlayerPrefs.SetInt(AchievementsRewardsClaimedKey, data.achievementsRewardsClaimed);

        PlayerPrefs.SetInt(BronzeChestsKey, data.bronzeChests);
        PlayerPrefs.SetInt(SilverChestsKey, data.silverChests);
        PlayerPrefs.SetInt(GoldChestsKey, data.goldChests);
        PlayerPrefs.SetInt(LegendaryChestsKey, data.legendaryChests);
        PlayerPrefs.SetInt(BronzeKeysKey, data.bronzeKeys);
        PlayerPrefs.SetInt(SilverKeysKey, data.silverKeys);
        PlayerPrefs.SetInt(GoldKeysKey, data.goldKeys);
        PlayerPrefs.SetInt(LegendaryKeysKey, data.legendaryKeys);
        PlayerPrefs.SetInt(TotalChestsOpenedV2Key, data.totalChestsOpenedV2);
        PlayerPrefs.SetInt(BestChestRarityKey, data.bestChestRarity);
        PlayerPrefs.SetInt(
            DuelTrophiesV2Key,
            data.duelTrophiesV2
        );
        PlayerPrefs.SetInt(DuelWinsV2Key, data.duelWinsV2);
        PlayerPrefs.SetInt(DuelLossesV2Key, data.duelLossesV2);
        PlayerPrefs.SetInt(DuelMatchesV2Key, data.duelMatchesV2);
        PlayerPrefs.SetInt(
            DuelBestWinStreakV2Key,
            data.duelBestWinStreakV2
        );
        PlayerPrefs.SetInt(
            DuelCurrentWinStreakV2Key,
            data.duelCurrentWinStreakV2
        );
        PlayerPrefs.SetInt(
            DuelDamageDealtV2Key,
            data.duelDamageDealtV2
        );

        PlayerPrefs.SetInt(
            CosmeticProgressionRewardsMaskKey,
            data.cosmeticProgressionRewardsMask
        );
        PlayerPrefs.SetInt(
            CosmeticMissionRewardsMaskKey,
            data.cosmeticMissionRewardsMask
        );
        PlayerPrefs.SetString(
            CosmeticAchievementRewardsMaskKey,
            data.cosmeticAchievementRewardsMask ?? "0"
        );
        PlayerPrefs.SetString(
            PendingCosmeticRewardsKey,
            data.pendingCosmeticRewards ?? ""
        );
        PlayerPrefs.SetInt(
            CosmeticDuplicateCompensationTotalKey,
            data.cosmeticDuplicateCompensationTotal
        );
        SaveAchievementRewardState(data);

        PlayerPrefs.Save();
    }

    private static void ResetLegacyPlayerPrefs()
    {
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.DeleteKey(PendingLeaderboardBestScoreKey);
        PlayerPrefs.DeleteKey(LastSubmittedLeaderboardBestScoreKey);
        PlayerPrefs.DeleteKey(LeaderboardConsentAcceptedKey);
        PlayerPrefs.DeleteKey(HighestLevelKey);
        PlayerPrefs.DeleteKey(BestComboKey);
        PlayerPrefs.DeleteKey(CoinsKey);
        PlayerPrefs.DeleteKey(MusicEnabledKey);
        PlayerPrefs.DeleteKey(SoundEnabledKey);
        PlayerPrefs.DeleteKey(VibrationEnabledKey);
        PlayerPrefs.DeleteKey(ScreenShakeEnabledKey);
        PlayerPrefs.DeleteKey(SelectedBowKey);
        PlayerPrefs.DeleteKey(UnlockedBowsMaskKey);

        PlayerPrefs.DeleteKey(TotalGamesKey);
        PlayerPrefs.DeleteKey(TotalShotsKey);
        PlayerPrefs.DeleteKey(TotalHitsKey);
        PlayerPrefs.DeleteKey(TotalMissesKey);
        PlayerPrefs.DeleteKey(TotalFruitsHitKey);
        PlayerPrefs.DeleteKey(TotalVegetablesHitKey);
        PlayerPrefs.DeleteKey(TotalVictimHitsKey);
        PlayerPrefs.DeleteKey(TotalPlayTimeSecondsKey);
        PlayerPrefs.DeleteKey(PerfectHitsKey);
        PlayerPrefs.DeleteKey(AchievementsMaskKey);
        PlayerPrefs.DeleteKey(WeatherEffectsEnabledKey);

        PlayerPrefs.DeleteKey(DailyQuestDateKey);
        PlayerPrefs.DeleteKey(DailyGamesKey);
        PlayerPrefs.DeleteKey(DailyHitsKey);
        PlayerPrefs.DeleteKey(DailyPerfectHitsKey);
        PlayerPrefs.DeleteKey(DailyBestComboKey);
        PlayerPrefs.DeleteKey(DailyClaimedMaskKey);
        PlayerPrefs.DeleteKey(TutorialCompletedKey);
        PlayerPrefs.DeleteKey(TotalStarsKey);
        PlayerPrefs.DeleteKey(CompletedRoundsKey);
        PlayerPrefs.DeleteKey(QualityLevelKey);
        PlayerPrefs.DeleteKey(SelectedWorldKey);
        PlayerPrefs.DeleteKey(UnlockedWorldsMaskKey);
        PlayerPrefs.DeleteKey(SelectedArenaIdKey);
        PlayerPrefs.DeleteKey(PlayerXpKey);
        PlayerPrefs.DeleteKey(PlayerRankKey);
        PlayerPrefs.DeleteKey(PlayerDisplayNameKey);
        PlayerPrefs.DeleteKey(TotalEarnedExperienceKey);
        PlayerPrefs.DeleteKey(ChestsOpenedKey);

        PlayerPrefs.DeleteKey(LastLoginRewardDateKey);
        PlayerPrefs.DeleteKey(LoginStreakKey);
        PlayerPrefs.DeleteKey(LoginRewardsClaimedKey);
        PlayerPrefs.DeleteKey(BossesDefeatedKey);
        PlayerPrefs.DeleteKey(BestBossLevelKey);
        PlayerPrefs.DeleteKey(SelectedArcherSkinKey);
        PlayerPrefs.DeleteKey(SelectedAvatarIdKey);
        PlayerPrefs.DeleteKey(UnlockedArcherSkinsMaskKey);
        PlayerPrefs.DeleteKey(SelectedArrowKey);
        PlayerPrefs.DeleteKey(UnlockedArrowsMaskKey);
        PlayerPrefs.DeleteKey(SelectedEffectKey);
        PlayerPrefs.DeleteKey(UnlockedEffectsMaskKey);
        PlayerPrefs.DeleteKey(EffectDataMigrationVersionKey);
        PlayerPrefs.DeleteKey(EquippedEffectIdKey);
        PlayerPrefs.DeleteKey(EquippedArrowIdKey);
        PlayerPrefs.DeleteKey(LegacySelectedFruitKey);
        PlayerPrefs.DeleteKey(LegacyUnlockedFruitsMaskKey);
        PlayerPrefs.DeleteKey(SelectedTargetModeKey);
        PlayerPrefs.DeleteKey(SelectedTargetKey);
        PlayerPrefs.DeleteKey(UnlockedTargetsMaskKey);
        PlayerPrefs.DeleteKey(PowerUpgradeLevelKey);
        PlayerPrefs.DeleteKey(StabilityUpgradeLevelKey);
        PlayerPrefs.DeleteKey(FortuneUpgradeLevelKey);
        PlayerPrefs.DeleteKey(MissionsDailyDateKey);
        PlayerPrefs.DeleteKey(MissionsWeeklyKeyKey);
        PlayerPrefs.DeleteKey(MissionsDailyFruitsKey);
        PlayerPrefs.DeleteKey(MissionsDailyPerfectsKey);
        PlayerPrefs.DeleteKey(MissionsDailyBossesKey);
        PlayerPrefs.DeleteKey(MissionsDailyGamesKey);
        PlayerPrefs.DeleteKey(MissionsDailyClaimedMaskKey);
        PlayerPrefs.DeleteKey(MissionsWeeklyFruitsKey);
        PlayerPrefs.DeleteKey(MissionsWeeklyPerfectsKey);
        PlayerPrefs.DeleteKey(MissionsWeeklyBossesKey);
        PlayerPrefs.DeleteKey(MissionsWeeklyGamesKey);
        PlayerPrefs.DeleteKey(MissionsWeeklyClaimedMaskKey);
        PlayerPrefs.DeleteKey(MissionsCompletedTotalKey);
        PlayerPrefs.DeleteKey(AchievementsClaimedV2Key);
        PlayerPrefs.DeleteKey(AchievementsRewardsClaimedKey);
        PlayerPrefs.DeleteKey(BronzeChestsKey);
        PlayerPrefs.DeleteKey(SilverChestsKey);
        PlayerPrefs.DeleteKey(GoldChestsKey);
        PlayerPrefs.DeleteKey(LegendaryChestsKey);
        PlayerPrefs.DeleteKey(BronzeKeysKey);
        PlayerPrefs.DeleteKey(SilverKeysKey);
        PlayerPrefs.DeleteKey(GoldKeysKey);
        PlayerPrefs.DeleteKey(LegendaryKeysKey);
        PlayerPrefs.DeleteKey(TotalChestsOpenedV2Key);
        PlayerPrefs.DeleteKey(BestChestRarityKey);
        PlayerPrefs.DeleteKey(DuelTrophiesV2Key);
        PlayerPrefs.DeleteKey(DuelWinsV2Key);
        PlayerPrefs.DeleteKey(DuelLossesV2Key);
        PlayerPrefs.DeleteKey(DuelMatchesV2Key);
        PlayerPrefs.DeleteKey(DuelBestWinStreakV2Key);
        PlayerPrefs.DeleteKey(DuelCurrentWinStreakV2Key);
        PlayerPrefs.DeleteKey(DuelDamageDealtV2Key);
        PlayerPrefs.DeleteKey(CosmeticProgressionRewardsMaskKey);
        PlayerPrefs.DeleteKey(CosmeticMissionRewardsMaskKey);
        PlayerPrefs.DeleteKey(CosmeticAchievementRewardsMaskKey);
        PlayerPrefs.DeleteKey(PendingCosmeticRewardsKey);
        PlayerPrefs.DeleteKey(CosmeticDuplicateCompensationTotalKey);
        PlayerPrefs.DeleteKey(AchievementRewardStateKey);
        PlayerPrefs.Save();
    }

    private static void LoadAchievementRewardState(SaveData data)
    {
        string json=PlayerPrefs.GetString(AchievementRewardStateKey,"");
        if(string.IsNullOrWhiteSpace(json))return;
        json=MigrateLegacyEquipmentJson(json);
        try
        {
            AchievementRewardState state=JsonUtility.FromJson<AchievementRewardState>(json);
            if(state==null)return;
            data.achievementProgress=state.progress??new List<AchievementProgressData>();
            data.unlockedProfileTitleIds=state.titles??new List<string>();
            data.selectedProfileTitleId=state.selectedTitle??"";
            data.unlockedAchievementAvatarIds=state.avatars??new List<string>();
            data.unlockedBowSkinIds=state.bowSkins??new List<string>();
            data.unlockedArrowSkinIds=state.arrowSkins??new List<string>();
            data.unlockedWeaponSkinIds=state.weaponSkins??new List<string>();
            data.unlockedProjectileSkinIds=state.projectileSkins??new List<string>();
            data.selectedWeaponId=state.selectedWeapon??"";
            data.selectedWeaponSkinId=state.selectedWeaponSkin??"";
            data.selectedProjectileId=state.selectedProjectile??"";
            data.selectedProjectileSkinId=state.selectedProjectileSkin??"";
            data.equippedBowId=state.equippedBow??"";
            data.selectedBowId=state.selectedBow??EvolvingEquipmentFamilies.BowCommonId;
            data.selectedArrowId=state.selectedArrow??EvolvingEquipmentFamilies.ArrowCommonId;
            data.lastSelectedBowId=state.lastBow??EquipmentCustomization.BowBaseSkinId;
            data.lastSelectedBowId=state.lastBow??EvolvingEquipmentFamilies.BowCommonId;
            data.lastSelectedArrowId=state.lastArrow??EquipmentCustomization.ArrowBaseSkinId;
            data.lastSelectedArrowId=state.lastArrow??EvolvingEquipmentFamilies.ArrowCommonId;
            data.unlockedBowIds=state.unlockedBows??new List<string>();
            data.unlockedArrowIds=state.unlockedArrows??new List<string>();
            data.targetHitCountsById=state.targetHits??new List<TargetHitCountData>();
            data.equipmentCustomizationVersion=state.equipmentVersion;
            data.equipmentFamilyMigrationVersion=Math.Max(
                1,state.equipmentFamilyMigrationVersion);
            data.singleArrowMigrationVersion=state.singleArrowMigrationVersion;
            data.singleEquippedBowMigrationVersion=
                state.singleEquippedBowMigrationVersion;
            data.goldTargetFeatureUnlocked=state.goldTargets;
            data.goldHealingVialFeatureUnlocked=state.goldVial;
            data.unlockedSpecialGoldTargetIds=state.specialGoldTargets??new List<string>();
            data.goldFruitHitCountsById=state.goldFruitHits??new List<TargetHitCountData>();
            data.goldTargetsHit=Math.Max(data.goldTargetsHit,state.goldTargetsHit);
            data.goldHealingVialsCollected=Math.Max(data.goldHealingVialsCollected,state.goldHealingVialsHit);
            data.equipmentFragments=state.equipmentFragments??new List<EquipmentFragmentEntry>();
            data.equipmentUpgrades=state.equipmentUpgrades??new List<EquipmentUpgradeEntry>();
            data.arrowProgression=state.arrowProgression??
                new List<ArrowProgressionEntry>();
            data.unlockedEffectIds=state.unlockedEffectIds??
                new List<string>();
            data.effectFragments=Math.Max(0,state.effectFragments);
            data.bowFragments=Math.Max(0,state.bowFragments);
            data.arrowFragments=Math.Max(0,state.arrowFragments);
            data.migration_universal_bow_fragments_v1=
                state.migration_universal_bow_fragments_v1;
            data.migration_universal_arrow_fragments_v1=
                state.migration_universal_arrow_fragments_v1;
            data.fragmentGamesWithoutReward=Math.Max(0,state.fragmentGamesWithoutReward);
            data.lastFragmentRewardRunNumber=state.lastFragmentRewardRunNumber;
            data.lastFragmentEquipmentId=state.lastFragmentEquipmentId??"";
            data.lastFragmentEquipmentType=state.lastFragmentEquipmentType;
            data.lastFragmentAmount=Math.Max(0,state.lastFragmentAmount);
            data.lastFragmentResultingAmount=Math.Max(0,state.lastFragmentResultingAmount);
            data.lastFragmentRequiredAmount=Math.Max(0,state.lastFragmentRequiredAmount);
            data.lastFragmentRewards=state.lastFragmentRewards??
                new List<EquipmentFragmentReward>();
            if (data.lastFragmentRewards.Count == 0 &&
                !string.IsNullOrWhiteSpace(data.lastFragmentEquipmentId) &&
                data.lastFragmentAmount > 0)
            {
                data.lastFragmentRewards.Add(new EquipmentFragmentReward
                {
                    equipmentId = data.lastFragmentEquipmentId,
                    equipmentType =
                        (EquipmentFamilyKind)data.lastFragmentEquipmentType,
                    amount = data.lastFragmentAmount,
                    resultingAmount = data.lastFragmentResultingAmount,
                    requiredAmount = data.lastFragmentRequiredAmount
                });
            }
            SpecialGoldTargetSystem.RepairPermanentUnlocks(data);
        }
        catch(Exception exception)
        {
            Debug.LogWarning("Etat des récompenses de succès illisible : "+exception.Message);
        }
    }

    private static string MigrateLegacyEquipmentJson(string json)
    {
        if(string.IsNullOrEmpty(json))return json;
        string oldWeapon="cross"+"bow";
        string oldProjectile="bo"+"lt";
        json=json
            .Replace("weapon_skin_"+oldWeapon+"_base","bow_common")
            .Replace("weapon_skin_"+oldWeapon+"_royal","bow_epic")
            .Replace("weapon_skin_"+oldWeapon+"_dragon","bow_legendary")
            .Replace("weapon_skin_"+oldWeapon+"_phoenix","bow_mythic")
            .Replace("gold_"+oldWeapon,"bow_mythic")
            .Replace("projectile_skin_"+oldProjectile+"_base","arrow_common")
            .Replace("projectile_skin_"+oldProjectile+"_hunting","arrow_rare")
            .Replace("projectile_skin_"+oldProjectile+"_royal","arrow_epic")
            .Replace("projectile_skin_"+oldProjectile+"_dragon_scale","arrow_legendary")
            .Replace("projectile_skin_"+oldProjectile+"_phoenix","arrow_mythic")
            .Replace("projectile_skin_"+oldProjectile+"_divine","arrow_ancestral")
            .Replace("gold_"+oldProjectile,"arrow_mythic");
        return json.Replace(oldWeapon,"bow").Replace(oldProjectile,"arrow");
    }

    private static void SaveAchievementRewardState(SaveData data)
    {
        AchievementRewardState state=new AchievementRewardState
        {
            progress=data.achievementProgress,
            titles=data.unlockedProfileTitleIds,
            selectedTitle=data.selectedProfileTitleId,
            avatars=data.unlockedAchievementAvatarIds,
            bowSkins=data.unlockedBowSkinIds,
            arrowSkins=data.unlockedArrowSkinIds,
            weaponSkins=data.unlockedWeaponSkinIds,
            projectileSkins=data.unlockedProjectileSkinIds,
            selectedWeapon=data.selectedWeaponId,
            selectedWeaponSkin=data.selectedWeaponSkinId,
            selectedProjectile=data.selectedProjectileId,
            selectedProjectileSkin=data.selectedProjectileSkinId,
            equippedBow=data.equippedBowId,
            selectedBow=data.selectedBowId,
            selectedArrow=data.selectedArrowId,
            lastBow=data.lastSelectedBowId,
            lastArrow=data.lastSelectedArrowId,
            unlockedBows=data.unlockedBowIds,
            unlockedArrows=data.unlockedArrowIds,
            targetHits=data.targetHitCountsById,
            equipmentVersion=data.equipmentCustomizationVersion,
            equipmentFamilyMigrationVersion=data.equipmentFamilyMigrationVersion,
            singleArrowMigrationVersion=data.singleArrowMigrationVersion,
            singleEquippedBowMigrationVersion=
                data.singleEquippedBowMigrationVersion,
            goldTargets=data.goldTargetFeatureUnlocked,
            goldVial=data.goldHealingVialFeatureUnlocked,
            specialGoldTargets=data.unlockedSpecialGoldTargetIds,
            goldFruitHits=data.goldFruitHitCountsById,
            goldTargetsHit=data.goldTargetsHit,
            goldHealingVialsHit=data.goldHealingVialsCollected,
            equipmentFragments=data.equipmentFragments,
            equipmentUpgrades=data.equipmentUpgrades,
            arrowProgression=data.arrowProgression,
            unlockedEffectIds=data.unlockedEffectIds,
            effectFragments=data.effectFragments,
            bowFragments=data.bowFragments,
            arrowFragments=data.arrowFragments,
            migration_universal_bow_fragments_v1=
                data.migration_universal_bow_fragments_v1,
            migration_universal_arrow_fragments_v1=
                data.migration_universal_arrow_fragments_v1,
            fragmentGamesWithoutReward=data.fragmentGamesWithoutReward,
            lastFragmentRewardRunNumber=data.lastFragmentRewardRunNumber,
            lastFragmentEquipmentId=data.lastFragmentEquipmentId,
            lastFragmentEquipmentType=data.lastFragmentEquipmentType,
            lastFragmentAmount=data.lastFragmentAmount,
            lastFragmentResultingAmount=data.lastFragmentResultingAmount,
            lastFragmentRequiredAmount=data.lastFragmentRequiredAmount,
            lastFragmentRewards=data.lastFragmentRewards
        };
        PlayerPrefs.SetString(AchievementRewardStateKey,JsonUtility.ToJson(state));
    }

    private static double ReadNonNegativeDouble(string key)
    {
        string value = PlayerPrefs.GetString(key, "0");
        double parsed;
        return double.TryParse(
                   value,
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   out parsed) &&
               !double.IsNaN(parsed) &&
               !double.IsInfinity(parsed) &&
               parsed >= 0d
            ? parsed
            : 0d;
    }

    private static long ReadNonNegativeLong(string key)
    {
        long parsed;
        return long.TryParse(
                   PlayerPrefs.GetString(key, "0"),
                   NumberStyles.Integer,
                   CultureInfo.InvariantCulture,
                   out parsed) &&
               parsed >= 0L
            ? parsed
            : 0L;
    }
}

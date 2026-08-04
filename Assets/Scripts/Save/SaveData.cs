[System.Serializable]
public sealed class SaveData
{
    // Succès V3 : identifiants stables, collections JSON compatibles avec les
    // anciennes sauvegardes (Unity initialise les champs absents par défaut).
    public System.Collections.Generic.List<AchievementProgressData> achievementProgress = new System.Collections.Generic.List<AchievementProgressData>();
    public System.Collections.Generic.List<string> unlockedProfileTitleIds = new System.Collections.Generic.List<string>();
    public string selectedProfileTitleId = "";
    public System.Collections.Generic.List<string> unlockedAchievementAvatarIds = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<string> unlockedBowSkinIds = new System.Collections.Generic.List<string>();
    public string selectedBowSkinId = "";
    public System.Collections.Generic.List<string> unlockedArrowSkinIds = new System.Collections.Generic.List<string>();
    public string selectedArrowSkinId = "";
    public string selectedWeaponId = "";
    public string selectedWeaponSkinId = "";
    public string selectedProjectileId = "";
    public string selectedProjectileSkinId = "";
    // Source unique de verite pour l'arc equipe. Les anciens champs selected*
    // sont conserves uniquement pour lire les sauvegardes historiques.
    public string equippedBowId = "bow_common";
    public string selectedBowId = "bow_common";
    public string selectedArrowId = "arrow_common";
    public string equippedArrowId = "arrow_common";
    public string equippedEffectId = "effect_none";
    public string lastSelectedBowId = "bow_common";
    public string lastSelectedArrowId = "arrow_common";
    public System.Collections.Generic.List<string> unlockedBowIds = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<string> unlockedArrowIds = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<string> unlockedWeaponSkinIds = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<string> unlockedProjectileSkinIds = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<TargetHitCountData> targetHitCountsById = new System.Collections.Generic.List<TargetHitCountData>();
    public System.Collections.Generic.List<EquipmentFragmentEntry> equipmentFragments = new System.Collections.Generic.List<EquipmentFragmentEntry>();
    public System.Collections.Generic.List<EquipmentUpgradeEntry> equipmentUpgrades = new System.Collections.Generic.List<EquipmentUpgradeEntry>();
    public System.Collections.Generic.List<ArrowProgressionEntry> arrowProgression =
        new System.Collections.Generic.List<ArrowProgressionEntry>();
    public System.Collections.Generic.List<string> unlockedEffectIds =
        new System.Collections.Generic.List<string>();
    public int effectFragments = 0;
    public int bowFragments = 0;
    public int arrowFragments = 0;
    public int migration_universal_bow_fragments_v1 = 0;
    public int migration_universal_arrow_fragments_v1 = 0;
    public int fragmentGamesWithoutReward = 0;
    public int lastFragmentRewardRunNumber = -1;
    public string lastFragmentEquipmentId = "";
    public int lastFragmentEquipmentType = 0;
    public int lastFragmentAmount = 0;
    public int lastFragmentResultingAmount = 0;
    public int lastFragmentRequiredAmount = 0;
    public System.Collections.Generic.List<EquipmentFragmentReward> lastFragmentRewards =
        new System.Collections.Generic.List<EquipmentFragmentReward>();
    public long totalFruitsHit = 0L;
    public long totalVegetablesHit = 0L;
    public long totalVictimHits = 0L;
    public int statisticsMigrationVersion = 0;
    public int equipmentCustomizationVersion = 0;
    public int equipmentFamilyMigrationVersion = 0;
    public int singleArrowMigrationVersion = 0;
    public int evolvingFamiliesMigrationVersion = 0;
    public int singleEquippedBowMigrationVersion = 0;
    public bool goldTargetFeatureUnlocked = false;
    public bool goldHealingVialFeatureUnlocked = false;
    public System.Collections.Generic.List<string> unlockedSpecialGoldTargetIds =
        new System.Collections.Generic.List<string>();
    public long goldTargetsHit = 0L;
    public long goldHealingVialsCollected = 0L;
    public System.Collections.Generic.List<TargetHitCountData> goldFruitHitCountsById =
        new System.Collections.Generic.List<TargetHitCountData>();
    public int lastGoldVialSpawnLevel = -1000;
    // Save System V2 — versionnement et diagnostic.
    public int saveSchemaVersion = 2;
    public string lastSavedUtc = "";

    public int bestScore = 0;
    public int pendingLeaderboardBestScore = 0;
    public int lastSubmittedLeaderboardBestScore = 0;
    public bool leaderboardConsentAccepted = false;
    public int highestLevel = 1;
    public int bestCombo = 0;
    public int coins = 0;
    public bool musicEnabled = true;
    public bool soundEnabled = true;
    public bool vibrationEnabled = true;
    public bool screenShakeEnabled = true;
    public int selectedBow = 0;
    public int unlockedBowsMask = 1;

    public int totalGames = 0;
    public int totalShots = 0;
    public int totalHits = 0;
    public int iceArrowFruitHits = 0;
    public int totalMisses = 0;
    // Temps actif cumulé en gameplay. Double conserve une précision stable
    // même après plusieurs milliers d'heures.
    public double totalPlayTimeSeconds = 0d;
    // Statistique historique conservée pour lire les anciennes sauvegardes.
    // Elle ne pilote plus aucun objectif, déblocage ou récompense.
    public int perfectHits = 0;
    public int achievementsMask = 0;
    public bool weatherEffectsEnabled = true;

    public string dailyQuestDate = "";
    public int dailyGames = 0;
    public int dailyHits = 0;
    // Compatibilité de sauvegarde uniquement.
    public int dailyPerfectHits = 0;
    public int dailyBestCombo = 0;
    public int dailyClaimedMask = 0;

    public bool tutorialCompleted = false;

    public int totalStars = 0;
    public int completedRounds = 0;
    public int qualityLevel = 2;
    public int selectedWorld = 0;
    public int unlockedWorldsMask = 1;
    public string selectedArenaId = ArenaCatalog.DefaultArenaId;
    public string equippedArenaId = ArenaCatalog.DefaultArenaId;

    public int playerXp = 0;
    public int playerRank = 1;
    public string playerDisplayName = "Joueur";
    // Ancienne statistique conservee uniquement pour lire les sauvegardes
    // existantes. Le total affiche est derive du rang et de playerXp.
    public long totalEarnedExperience = 0L;
    public int chestsOpened = 0;

    public string lastLoginRewardDate = "";
    public int loginStreak = 0;
    public int loginRewardsClaimed = 0;

    public int bossesDefeated = 0;
    public int bestBossLevel = 0;

    public int selectedArcherSkin = 0;
    public int unlockedArcherSkinsMask = 3;
    // Identifiants stables des personnages. Les champs numeriques ci-dessus
    // restent des miroirs de compatibilite pour les sauvegardes historiques.
    public string equippedCharacterId = "character_rowan";
    public System.Collections.Generic.List<string> unlockedCharacterIds =
        new System.Collections.Generic.List<string>();
    public int characterStableIdMigrationVersion = 0;
    // Portrait du profil, distinct du personnage jouable equipe.
    // -1 signale une ancienne sauvegarde qui doit etre migree une seule fois.
    public int selectedAvatarId = -1;

    // Progression visuelle des deux héros (1 à 5).
    public int rowanEvolutionLevel = 1;
    public int lyraEvolutionLevel = 1;

    public int selectedArrow = 0;
    public int unlockedArrowsMask = 1;

    // Effets de flèche — données dédiées.
    public int selectedEffect = 0;
    public int unlockedEffectsMask = 1;
    public int effectDataMigrationVersion = 0;

    // Anciens champs conservés uniquement pour la migration des sauvegardes
    // créées avant la séparation Effets / Fruits.
    public int selectedFruit = 0;
    public int unlockedFruitsMask = 1;

    // Correctif 33 - Collection V2 des cibles.
    // 0 = Mixte, 1 = Fruits, 2 = Légumes.
    public int selectedTargetMode = 0;
    public int selectedTarget = 0;
    // Les quatre premiers fruits sont disponibles au démarrage.
    public int unlockedTargetsMask = 15;

    public int economyVersion = 0;

    // V4 Sprint 8 — cosmetic reward progression.
    public int cosmeticProgressionRewardsMask = 0;
    public int cosmeticMissionRewardsMask = 0;
    public string cosmeticAchievementRewardsMask = "0";
    public string pendingCosmeticRewards = "";
    public int cosmeticDuplicateCompensationTotal = 0;
    public int totalRunRewardCoinsV4 = 0;
    public int bestRunRewardCoinsV4 = 0;
    public int simplifiedProgressionVersion = 11;

    public int powerUpgradeLevel = 0;
    public int stabilityUpgradeLevel = 0;
    public int fortuneUpgradeLevel = 0;

    public string missionsDailyDate = "";
    public string missionsWeeklyKey = "";
    public int missionsDailyFruits = 0;
    // Anciens compteurs de missions parfaites, conservés mais non consultés.
    public int missionsDailyPerfects = 0;
    public int missionsDailyBosses = 0;
    public int missionsDailyGames = 0;
    public int missionsDailyClaimedMask = 0;
    public int missionsWeeklyFruits = 0;
    public int missionsWeeklyPerfects = 0;
    public int missionsWeeklyBosses = 0;
    public int missionsWeeklyGames = 0;
    public int missionsWeeklyClaimedMask = 0;
    public int missionsCompletedTotal = 0;

    public string achievementsClaimedV2 = "0";
    public int achievementsRewardsClaimed = 0;

    public int bronzeChests = 1;
    public int silverChests = 0;
    public int goldChests = 0;
    public int legendaryChests = 0;

    public int bronzeKeys = 1;
    public int silverKeys = 0;
    public int goldKeys = 0;
    public int legendaryKeys = 0;

    public int totalChestsOpenedV2 = 0;
    public int bestChestRarity = 0;

    public int duelTrophiesV2 = 0;
    public int duelWinsV2 = 0;
    public int duelLossesV2 = 0;
    public int duelMatchesV2 = 0;
    public int duelBestWinStreakV2 = 0;
    public int duelCurrentWinStreakV2 = 0;
    public int duelDamageDealtV2 = 0;
    // V4 progression
    public int levelsCompletedV4 = 0;
    public int heartsRecoveredV4 = 0;
    public bool v4MigrationApplied = false;

    public void SanitizeForV4()
    {
        if (string.IsNullOrWhiteSpace(equippedArenaId))
            equippedArenaId = string.IsNullOrWhiteSpace(selectedArenaId)
                ? ArenaCatalog.DefaultArenaId
                : selectedArenaId;
        ArenaCatalog.ResolveAndRepair(this);
        selectedArenaId = equippedArenaId;
        if (achievementProgress == null) achievementProgress = new System.Collections.Generic.List<AchievementProgressData>();
        if (unlockedProfileTitleIds == null) unlockedProfileTitleIds = new System.Collections.Generic.List<string>();
        if (unlockedAchievementAvatarIds == null) unlockedAchievementAvatarIds = new System.Collections.Generic.List<string>();
        if (unlockedBowSkinIds == null) unlockedBowSkinIds = new System.Collections.Generic.List<string>();
        if (unlockedArrowSkinIds == null) unlockedArrowSkinIds = new System.Collections.Generic.List<string>();
        ArrowEvolutionSystem.MigrateLegacyProgression(this);
        EvolvingEquipmentFamilies.Sanitize(this);
        EquipmentFragmentInventory.Sanitize(this);
        if (lastFragmentRewards == null)
            lastFragmentRewards = new System.Collections.Generic.List<EquipmentFragmentReward>();
        EquipmentUpgradeSystem.Sanitize(this);
        if (unlockedSpecialGoldTargetIds == null) unlockedSpecialGoldTargetIds = new System.Collections.Generic.List<string>();
        if (goldFruitHitCountsById == null) goldFruitHitCountsById = new System.Collections.Generic.List<TargetHitCountData>();
        if (selectedProfileTitleId == null) selectedProfileTitleId = "";
        if (selectedBowSkinId == null) selectedBowSkinId = "";
        if (selectedArrowSkinId == null) selectedArrowSkinId = "";
        if (unlockedEffectIds == null)
            unlockedEffectIds = new System.Collections.Generic.List<string>();
        EquipmentCustomization.Migrate(this);
        if (string.IsNullOrEmpty(equippedArrowId))
            equippedArrowId = string.IsNullOrEmpty(selectedArrowId)
                ? EquipmentCustomization.ArrowBaseSkinId
                : selectedArrowId;
        ProjectileEffectSelection.Sanitize(this);
        equipmentFamilyMigrationVersion = System.Math.Max(
            1, equipmentFamilyMigrationVersion);
        if (statisticsMigrationVersion < 1)
        {
            // Les anciens totalHits restent la source historique du total.
            // La ventilation fruit/légume/victime est impossible à reconstruire.
            totalFruitsHit = System.Math.Max(0L, totalFruitsHit);
            totalVegetablesHit = System.Math.Max(0L, totalVegetablesHit);
            totalVictimHits = System.Math.Max(0L, totalVictimHits);
            statisticsMigrationVersion = 1;
        }
        goldTargetsHit = System.Math.Max(0L, goldTargetsHit);
        goldHealingVialsCollected = System.Math.Max(0L, goldHealingVialsCollected);
        SpecialGoldTargetSystem.RepairPermanentUnlocks(this);
        bestScore = UnityEngine.Mathf.Max(0, bestScore);
        lastSubmittedLeaderboardBestScore = UnityEngine.Mathf.Clamp(lastSubmittedLeaderboardBestScore, 0, bestScore);
        pendingLeaderboardBestScore = UnityEngine.Mathf.Max(pendingLeaderboardBestScore,
            bestScore > lastSubmittedLeaderboardBestScore ? bestScore : 0);
        if (string.IsNullOrWhiteSpace(playerDisplayName))
            playerDisplayName = "Joueur";
        playerDisplayName = playerDisplayName.Trim().Replace("\r", "").Replace("\n", "");
        if (playerDisplayName.Length > 16)
            playerDisplayName = playerDisplayName.Substring(0, 16);
        if (totalEarnedExperience < 0L)
            totalEarnedExperience = 0L;

        if (double.IsNaN(totalPlayTimeSeconds) ||
            double.IsInfinity(totalPlayTimeSeconds) ||
            totalPlayTimeSeconds < 0d)
        {
            totalPlayTimeSeconds = 0d;
        }

        // Legacy systems removed from gameplay/UI in V4.
        totalStars = 0;
        completedRounds = 0;
        selectedWorld = 0;
        unlockedWorldsMask = 1;
        bossesDefeated = 0;
        bestBossLevel = 0;
        missionsDailyBosses = 0;
        missionsWeeklyBosses = 0;
        duelTrophiesV2 = 0;
        duelWinsV2 = 0;
        duelLossesV2 = 0;
        duelMatchesV2 = 0;
        duelBestWinStreakV2 = 0;
        duelCurrentWinStreakV2 = 0;
        duelDamageDealtV2 = 0;

        unlockedBowsMask |= 1;
        unlockedArrowsMask |= 1;
        // Migration : le bit historique de Lyra (id 1) devient Evora sans perte.
        unlockedArcherSkinsMask |= 3;
        // Migration 1 : anciennes données "fruit" utilisées comme effets.
        if (effectDataMigrationVersion < 1)
        {
            unlockedEffectsMask |= unlockedFruitsMask;
            if (selectedEffect == 0 && selectedFruit > 0)
                selectedEffect = selectedFruit;

            effectDataMigrationVersion = 1;
        }

        // Migration 2 : ancien catalogue de 4 effets vers les 4 effets définitifs.
        // Ancien ordre :
        // 0 Étincelle, 1 Braise, 2 Givre, 3 Émeraude, 4 Foudre, 5 Dragon.
        // Nouvel ordre :
        // 0 Étincelle, 1 Glace, 2 Poison, 3 Feu.
        if (effectDataMigrationVersion < 2)
        {
            int oldMask = unlockedEffectsMask;
            int newMask = 1; // Étincelle toujours disponible.

            if ((oldMask & (1 << 2)) != 0)
                newMask |= 1 << 1; // Givre -> Glace.

            if ((oldMask & (1 << 3)) != 0)
                newMask |= 1 << 2; // Émeraude -> Poison.

            if ((oldMask & ((1 << 1) | (1 << 5))) != 0)
                newMask |= 1 << 3; // Braise ou Dragon -> Feu.

            // Foudre est fusionnée avec Étincelle.
            if ((oldMask & (1 << 4)) != 0)
                newMask |= 1 << 0;

            switch (selectedEffect)
            {
                case 1:
                case 5:
                    selectedEffect = 3;
                    break;

                case 2:
                    selectedEffect = 1;
                    break;

                case 3:
                    selectedEffect = 2;
                    break;

                case 4:
                    selectedEffect = 0;
                    break;

                default:
                    selectedEffect = 0;
                    break;
            }

            unlockedEffectsMask = newMask;
            effectDataMigrationVersion = 2;
        }

        unlockedEffectsMask &= 0x3F;
        unlockedEffectsMask |= 1;
        selectedEffect = UnityEngine.Mathf.Clamp(selectedEffect,0,5);

        // Miroir de compatibilité. Le jeu n'utilise plus ces champs.
        unlockedFruitsMask = unlockedEffectsMask;
        selectedFruit = selectedEffect;

        selectedTargetMode = UnityEngine.Mathf.Clamp(selectedTargetMode,0,2);
        // 0..25 inclut les nouveaux fruits. L'id historique 5 (pêche) est
        // volontairement conservé ici puis remplacé par CollectionManager,
        // qui connaît la liste active et garde le reste du profil intact.
        selectedTarget = UnityEngine.Mathf.Clamp(selectedTarget,0,25);
        unlockedTargetsMask |= 0x0F;

        selectedBow = UnityEngine.Mathf.Clamp(selectedBow,0,3);
        selectedArrow = UnityEngine.Mathf.Clamp(selectedArrow,0,5);
        selectedArcherSkin = UnityEngine.Mathf.Clamp(selectedArcherSkin,0,6);
        if ((selectedAvatarId < 0 &&
             (!ProfileAvatarSelection.IsAchievementAvatarId(selectedAvatarId) ||
              !unlockedAchievementAvatarIds.Contains(
                  ProfileAvatarSelection.GetAchievementRewardId(selectedAvatarId)))) ||
            selectedAvatarId > 5)
            selectedAvatarId = selectedArcherSkin;
        rowanEvolutionLevel = UnityEngine.Mathf.Clamp(rowanEvolutionLevel,1,5);
        lyraEvolutionLevel = UnityEngine.Mathf.Clamp(lyraEvolutionLevel,1,5);
        selectedEffect = UnityEngine.Mathf.Clamp(selectedEffect,0,5);
        selectedFruit = selectedEffect;

        if (pendingCosmeticRewards == null)
            pendingCosmeticRewards = "";

        if (string.IsNullOrEmpty(
                cosmeticAchievementRewardsMask))
        {
            cosmeticAchievementRewardsMask = "0";
        }

        economyVersion = 8;
        v4MigrationApplied = true;
    }

}

using System;
using System.Collections.Generic;
using UnityEngine;

public enum RewardSource
{
    Progression = 0,
    Challenge = 1
}

public enum RewardState
{
    Locked = 0,
    Available = 1,
    Claimed = 2
}

/// <summary>
/// Statistique globale utilisée comme condition de déblocage.
/// Ces valeurs correspondent uniquement aux données affichées dans le menu
/// Statistiques afin que la Collection et les records utilisent la même source.
/// </summary>
public enum RewardStatistic
{
    BestScore = 0,
    HighestLevel = 1,
    BestCombo = 2,
    TotalGames = 3,
    TotalShots = 4,
    TotalHits = 5,
    PlayerRank = 6
}

[Serializable]
public sealed class RewardDefinition
{
    public int Id;
    public string Name;
    public string Description;
    public RewardSource Source;
    public RewardStatistic Statistic;
    public int RequiredValue;
    public CollectionCategory Category;
    public int CollectionItemId;
    public int DuplicateCoins;

    public RewardDefinition(
        int id,
        string name,
        string description,
        RewardSource source,
        RewardStatistic statistic,
        int requiredValue,
        CollectionCategory category,
        int collectionItemId,
        int duplicateCoins)
    {
        Id = id;
        Name = name;
        Description = description;
        Source = source;
        Statistic = statistic;
        RequiredValue = requiredValue;
        Category = category;
        CollectionItemId = collectionItemId;
        DuplicateCoins = duplicateCoins;
    }
}

[DefaultExecutionOrder(-9400)]
public sealed class RewardManager : MonoBehaviour
{
    public static RewardManager Instance
    {
        get;
        private set;
    }

    public event Action RewardsChanged;

    private readonly List<RewardDefinition> rewards =
        new List<RewardDefinition>();

    private SaveData save;
    private bool initialized;
    private bool refreshingAvailability;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject("RewardManager");

        root.AddComponent<RewardManager>();
        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Initialize();
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveChanged +=
                HandleSharedSaveChanged;
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveChanged -=
                HandleSharedSaveChanged;
        }
    }

    private void HandleSharedSaveChanged(
        SaveData sharedSave)
    {
        if (sharedSave == null)
            return;

        save = sharedSave;
        save.SanitizeForV4();

        RewardsChanged?.Invoke();
    }

    public void Initialize()
    {
        if (initialized)
            return;

        initialized = true;

        BuildRewardCatalog();
        ReloadSave();
        RefreshAvailability();
    }

    public void ReloadSave()
    {
        SynchronizeProgressCounters();
    }

    // Les compteurs des récompenses sont monotones : ils ne doivent jamais
    // revenir en arrière. Cette synchronisation réunit la sauvegarde partagée
    // en mémoire et la dernière copie PlayerPrefs afin que le menu lise
    // toujours le rang, les parties et le meilleur combo les plus récents.
    public void SynchronizeProgressCounters()
    {
        SaveData shared = null;

        if (GameManager.Instance != null)
            shared = GameManager.Instance.GetSharedSave();

        SaveData persisted = SaveSystem.Load();

        if (shared == null)
            shared = persisted ?? new SaveData();

        if (persisted != null &&
            !object.ReferenceEquals(shared, persisted))
        {
            shared.playerRank = Mathf.Max(
                shared.playerRank,
                persisted.playerRank
            );

            shared.playerXp = Mathf.Max(
                shared.playerXp,
                persisted.playerXp
            );

            shared.totalGames = Mathf.Max(
                shared.totalGames,
                persisted.totalGames
            );

            shared.bestCombo = Mathf.Max(
                shared.bestCombo,
                persisted.bestCombo
            );

            shared.bestScore = Mathf.Max(
                shared.bestScore,
                persisted.bestScore
            );

            shared.highestLevel = Mathf.Max(
                shared.highestLevel,
                persisted.highestLevel
            );

            shared.totalShots = Mathf.Max(
                shared.totalShots,
                persisted.totalShots
            );

            shared.totalHits = Mathf.Max(
                shared.totalHits,
                persisted.totalHits
            );

            shared.perfectHits = Mathf.Max(
                shared.perfectHits,
                persisted.perfectHits
            );
        }

        shared.SanitizeForV4();
        save = shared;
    }

    private SaveData GetSharedSave()
    {
        if (GameManager.Instance != null)
        {
            SaveData shared =
                GameManager.Instance
                    .GetSharedSave();

            if (!object.ReferenceEquals(
                    save,
                    shared))
            {
                save = shared;
            }
        }
        else if (save == null)
        {
            ReloadSave();
        }

        return save;
    }

    public IReadOnlyList<RewardDefinition> GetRewards()
    {
        Initialize();
        GetSharedSave();
        return rewards;
    }

    public IReadOnlyList<RewardDefinition> GetRewards(
        RewardSource source)
    {
        Initialize();
        GetSharedSave();

        List<RewardDefinition> result =
            new List<RewardDefinition>();

        for (int i = 0;
             i < rewards.Count;
             i++)
        {
            if (rewards[i].Source == source)
                result.Add(rewards[i]);
        }

        return result;
    }

    public RewardDefinition GetReward(
        int rewardId)
    {
        Initialize();
        GetSharedSave();

        for (int i = 0;
             i < rewards.Count;
             i++)
        {
            if (rewards[i].Id == rewardId)
                return rewards[i];
        }

        return null;
    }

    public RewardState GetState(
        int rewardId)
    {
        RewardDefinition reward =
            GetReward(rewardId);

        if (reward == null)
            return RewardState.Locked;

        if (IsClaimed(reward) ||
            IsRewardItemAlreadyUnlocked(
                reward))
        {
            return RewardState.Claimed;
        }

        if (CollectionManager.Instance == null ||
            !CollectionManager.Instance.MeetsRankRequirement(
                reward.Category,
                reward.CollectionItemId,
                reward.Statistic == RewardStatistic.PlayerRank ? reward.RequiredValue : 0))
        {
            return RewardState.Locked;
        }

        return GetProgress(reward) >=
               reward.RequiredValue
            ? RewardState.Available
            : RewardState.Locked;
    }

    public int GetProgress(
        int rewardId)
    {
        RewardDefinition reward =
            GetReward(rewardId);

        return reward == null
            ? 0
            : GetProgress(reward);
    }

    public float GetProgress01(
        int rewardId)
    {
        RewardDefinition reward =
            GetReward(rewardId);

        if (reward == null ||
            reward.RequiredValue <= 0)
        {
            return 0f;
        }

        return Mathf.Clamp01(
            GetProgress(reward) /
            (float)reward.RequiredValue
        );
    }

    public bool CanClaim(
        int rewardId)
    {
        return
            GetState(rewardId) ==
            RewardState.Available;
    }

    public bool Claim(
        int rewardId,
        bool equipImmediately = false)
    {
        Initialize();
        GetSharedSave();

        RewardDefinition reward =
            GetReward(rewardId);

        if (reward == null ||
            !CanClaim(rewardId))
        {
            return false;
        }

        GrantRewardInternal(
            reward,
            equipImmediately
        );

        SaveAndNotify();
        return true;
    }

    public void RefreshAvailability()
    {
        Initialize();
        GetSharedSave();

        if (refreshingAvailability)
        {
            RewardsChanged?.Invoke();
            return;
        }

        refreshingAvailability = true;

        try
        {
            if (CollectionManager.Instance != null)
                CollectionManager.Instance.ReloadSave();

            bool grantedAny = false;

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardDefinition candidate = rewards[i];

                if (candidate.Source !=
                    RewardSource.Progression)
                {
                    continue;
                }

                if (GetState(candidate.Id) !=
                    RewardState.Available)
                {
                    continue;
                }

                GrantRewardInternal(
                    candidate,
                    false
                );

                grantedAny = true;
            }

            if (grantedAny)
                SaveAndNotify();
            else
                RewardsChanged?.Invoke();

            if (RewardPopupController.Instance != null)
                RewardPopupController.Instance.TryOpenNextReward();
        }
        finally
        {
            refreshingAvailability = false;
        }
    }

    private void GrantRewardInternal(
        RewardDefinition reward,
        bool equipImmediately)
    {
        if (reward == null)
            return;

        bool alreadyUnlocked =
            CollectionManager.Instance != null &&
            CollectionManager.Instance.IsUnlocked(
                reward.Category,
                reward.CollectionItemId
            );

        if (alreadyUnlocked)
        {
            int compensation =
                Mathf.Max(0, reward.DuplicateCoins);

            save.coins += compensation;
            save.cosmeticDuplicateCompensationTotal += compensation;
        }
        else if (CollectionManager.Instance != null)
        {
            CollectionManager.Instance.Unlock(
                reward.Category,
                reward.CollectionItemId,
                equipImmediately
            );

            QueueRewardPopup(
                reward.Category,
                reward.CollectionItemId
            );
        }

        SetClaimed(reward, true);
    }

    public int CountAvailable()
    {
        Initialize();
        GetSharedSave();

        int count = 0;

        for (int i = 0;
             i < rewards.Count;
             i++)
        {
            if (GetState(rewards[i].Id) ==
                RewardState.Available)
            {
                count++;
            }
        }

        return count;
    }

    public int CountClaimed()
    {
        Initialize();
        GetSharedSave();

        int count = 0;

        for (int i = 0;
             i < rewards.Count;
             i++)
        {
            if (GetState(rewards[i].Id) ==
                RewardState.Claimed)
            {
                count++;
            }
        }

        return count;
    }

    public bool HasAvailableRewards()
    {
        return CountAvailable() > 0;
    }

    public string GetStateLabel(
        int rewardId)
    {
        RewardState state =
            GetState(rewardId);

        switch (state)
        {
            case RewardState.Available:
                return "RÉCUPÉRER";

            case RewardState.Claimed:
                return "ACQUISE";

            default:
                RewardDefinition reward =
                    GetReward(rewardId);

                if (reward == null)
                    return "VERROUILLÉE";

                return
                    Mathf.Min(
                        GetProgress(reward),
                        reward.RequiredValue
                    ) +
                    " / " +
                    reward.RequiredValue;
        }
    }

    public RewardDefinition GetRewardForItem(
        CollectionCategory category,
        int collectionItemId,
        RewardSource? source = null)
    {
        Initialize();
        GetSharedSave();

        for (int i = 0;
             i < rewards.Count;
             i++)
        {
            RewardDefinition reward =
                rewards[i];

            if (reward.Category != category ||
                reward.CollectionItemId !=
                    collectionItemId)
            {
                continue;
            }

            if (source.HasValue &&
                reward.Source != source.Value)
            {
                continue;
            }

            return reward;
        }

        return null;
    }

    public bool IsRankUnlock(
        CollectionCategory category,
        int collectionItemId,
        out int requiredRank)
    {
        RewardDefinition reward =
            GetRewardForItem(
                category,
                collectionItemId,
                RewardSource.Progression
            );

        requiredRank =
            reward != null && CollectionManager.Instance != null
            ? CollectionManager.Instance.GetRequiredRank(
                category,
                collectionItemId,
                reward.RequiredValue)
            : 0;

        return reward != null;
    }

    public int GetRequiredRank(RewardDefinition reward)
    {
        if (reward == null || CollectionManager.Instance == null)
            return 0;

        int existingRank = reward.Statistic == RewardStatistic.PlayerRank
            ? reward.RequiredValue
            : 0;
        return CollectionManager.Instance.GetRequiredRank(
            reward.Category,
            reward.CollectionItemId,
            existingRank);
    }

    public string GetUnlockDescription(RewardDefinition reward)
    {
        if (reward == null)
            return string.Empty;

        int requiredRank = GetRequiredRank(reward);
        string rankLine = requiredRank > 0
            ? "Débloqué au rang " + requiredRank
            : string.Empty;

        if (reward.Statistic == RewardStatistic.PlayerRank)
            return rankLine;

        return string.IsNullOrEmpty(rankLine)
            ? reward.Description
            : reward.Description + "\n" + rankLine;
    }

    public Texture2D LoadRewardPreview(
        int rewardId)
    {
        RewardDefinition reward =
            GetReward(rewardId);

        if (reward == null ||
            CollectionManager.Instance == null)
        {
            return null;
        }

        return CollectionManager.Instance.LoadPreview(
            reward.Category,
            reward.CollectionItemId
        );
    }

    private bool IsRewardItemAlreadyUnlocked(
        RewardDefinition reward)
    {
        return
            reward != null &&
            CollectionManager.Instance != null &&
            CollectionManager.Instance.IsUnlocked(
                reward.Category,
                reward.CollectionItemId
            );
    }

    private int GetProgress(
        RewardDefinition reward)
    {
        SynchronizeProgressCounters();

        if (reward == null || save == null)
            return 0;

        switch (reward.Statistic)
        {
            case RewardStatistic.BestScore:
                return Mathf.Max(0, save.bestScore);

            case RewardStatistic.HighestLevel:
                return Mathf.Max(1, save.highestLevel);

            case RewardStatistic.BestCombo:
                return Mathf.Max(0, save.bestCombo);

            case RewardStatistic.TotalGames:
                return Mathf.Max(0, save.totalGames);

            case RewardStatistic.TotalShots:
                return Mathf.Max(0, save.totalShots);

            case RewardStatistic.TotalHits:
                return Mathf.Max(0, save.totalHits);

            case RewardStatistic.PlayerRank:
                return Mathf.Max(1, save.playerRank);

            default:
                return 0;
        }
    }

    private bool IsClaimed(
        RewardDefinition reward)
    {
        int bitIndex =
            GetBitIndex(reward);

        int mask =
            reward.Source ==
            RewardSource.Progression
            ? save.cosmeticProgressionRewardsMask
            : save.cosmeticMissionRewardsMask;

        return
            (mask & (1 << bitIndex)) != 0;
    }

    private void SetClaimed(
        RewardDefinition reward,
        bool claimed)
    {
        int bitIndex =
            GetBitIndex(reward);

        int bit =
            1 << bitIndex;

        if (reward.Source ==
            RewardSource.Progression)
        {
            save.cosmeticProgressionRewardsMask =
                claimed
                ? save.cosmeticProgressionRewardsMask | bit
                : save.cosmeticProgressionRewardsMask & ~bit;
        }
        else
        {
            save.cosmeticMissionRewardsMask =
                claimed
                ? save.cosmeticMissionRewardsMask | bit
                : save.cosmeticMissionRewardsMask & ~bit;
        }
    }

    private int GetBitIndex(
        RewardDefinition reward)
    {
        if (reward.Source ==
            RewardSource.Progression)
        {
            return Mathf.Clamp(
                reward.Id,
                0,
                30
            );
        }

        return Mathf.Clamp(
            reward.Id - 100,
            0,
            30
        );
    }

    private void QueueRewardPopup(
        CollectionCategory category,
        int itemId)
    {
        string entry =
            ((int)category).ToString() +
            "," +
            itemId.ToString();

        if (string.IsNullOrEmpty(
                save.pendingCosmeticRewards))
        {
            save.pendingCosmeticRewards =
                entry;
        }
        else
        {
            save.pendingCosmeticRewards +=
                "|" +
                entry;
        }
    }

    private void SaveAndNotify()
    {
        SaveData current =
            GetSharedSave();

        current.SanitizeForV4();

        if (GameManager.Instance != null)
        {
            if (!object.ReferenceEquals(
                    GameManager.Instance.Save,
                    current))
            {
                GameManager.Instance
                    .ReplaceSharedSave(
                        current,
                        false
                    );
            }

            GameManager.Instance
                .SaveGame();

            save =
                GameManager.Instance
                    .GetSharedSave();
        }
        else
        {
            SaveSystem.Save(
                current
            );
        }

        RewardsChanged?.Invoke();
    }

    private void BuildRewardCatalog()
    {
        rewards.Clear();

        // Toutes les récompenses d'équipement reposent désormais uniquement
        // sur les sept valeurs visibles dans le menu Statistiques.
        // Les identifiants 10 à 15 évitent de réutiliser les anciens bits de
        // récompenses et préservent les sauvegardes déjà existantes.
        rewards.Add(new RewardDefinition(
            10, "CARREAU DU PHÉNIX", "Atteindre le rang 80.",
            RewardSource.Progression, RewardStatistic.PlayerRank, 80,
            CollectionCategory.Arrow, 1, 20));

        rewards.Add(new RewardDefinition(
            11, "ARBALÈTE ROYALE", "Atteindre le rang 5.",
            RewardSource.Progression, RewardStatistic.PlayerRank, 5,
            CollectionCategory.Bow, 1, 25));

        rewards.Add(new RewardDefinition(
            12, "CARREAU ROYAL", "Atteindre le rang 40.",
            RewardSource.Progression, RewardStatistic.PlayerRank, 40,
            CollectionCategory.Arrow, 2, 35));

        rewards.Add(new RewardDefinition(
            13, "ARBALÈTE DU PHÉNIX", "Atteindre le rang 80.",
            RewardSource.Progression, RewardStatistic.PlayerRank, 80,
            CollectionCategory.Bow, 2, 35));

        rewards.Add(new RewardDefinition(
            14, "CARREAU DE CHASSE", "Atteindre le rang 20.",
            RewardSource.Progression, RewardStatistic.PlayerRank, 20,
            CollectionCategory.Arrow, 3, 40));

        rewards.Add(new RewardDefinition(
            15, "ARBALÈTE DU DRAGON", "Obtenir un score de 25 000.",
            RewardSource.Progression, RewardStatistic.BestScore, 25000,
            CollectionCategory.Bow, 3, 60));

        SynchronizeRewardNamesWithCollection();
    }

    private void SynchronizeRewardNamesWithCollection()
    {
        if (CollectionManager.Instance == null)
            return;

        for (int i = 0; i < rewards.Count; i++)
        {
            RewardDefinition reward = rewards[i];
            CollectionItemData item =
                CollectionManager.Instance.GetItem(
                    reward.Category,
                    reward.CollectionItemId
                );

            if (item == null)
            {
                Debug.LogError(
                    "Récompense invalide : " +
                    reward.Id +
                    " ne correspond à aucun objet de collection (" +
                    reward.Category +
                    " / " +
                    reward.CollectionItemId +
                    ")."
                );
                continue;
            }

            reward.Name = item.Name;
        }
    }
}

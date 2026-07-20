using UnityEngine;

public sealed class ProgressionServiceV2
{
    public const int FirstRank = 1;

    private readonly ISaveRepositoryV2 saveRepository;
    private readonly GameEventBusV2 eventBus;

    public ProgressionServiceV2(
        ISaveRepositoryV2 saveRepository,
        GameEventBusV2 eventBus)
    {
        this.saveRepository = saveRepository;
        this.eventBus = eventBus;
    }

    public SaveData Load()
    {
        return saveRepository.Load();
    }

    public void AddCoins(int amount)
    {
        if (amount == 0)
            return;

        SaveData data = saveRepository.Load();
        int previous = data.coins;

        data.coins = Mathf.Max(0, data.coins + amount);
        saveRepository.Save(data);

        eventBus.Publish(
            new CoinsChangedEventV2(previous, data.coins)
        );
    }

    public void AddExperience(int amount)
    {
        int adjustedExperience =
            ExperienceGainPolicy.Adjust(amount);

        if (adjustedExperience <= 0)
            return;

        SaveData data = saveRepository.Load();
        int previousRank = data.playerRank;

        data.playerXp += adjustedExperience;

        int required = GetRequiredExperience(data.playerRank);

        while (data.playerXp >= required)
        {
            data.playerXp -= required;
            data.playerRank++;
            required = GetRequiredExperience(data.playerRank);
        }

        saveRepository.Save(data);

        if (previousRank != data.playerRank)
        {
            eventBus.Publish(
                new PlayerRankChangedEventV2(
                    previousRank,
                    data.playerRank
                )
            );
        }
    }

    public int GetRequiredExperience(int rank)
    {
        return 250 + Mathf.Max(0, rank - 1) * 90;
    }

    public long GetTotalAccumulatedExperience(SaveData data)
    {
        if (data == null)
            return 0L;

        int currentRank = Mathf.Max(FirstRank, data.playerRank);
        long total = 0L;

        for (int rank = FirstRank; rank < currentRank; rank++)
        {
            int requiredExperience = GetRequiredExperience(rank);
            if (total > long.MaxValue - requiredExperience)
                return long.MaxValue;

            total += (long)requiredExperience;
        }

        long currentRankExperience = Mathf.Max(0, data.playerXp);
        return total > long.MaxValue - currentRankExperience
            ? long.MaxValue
            : total + currentRankExperience;
    }
}

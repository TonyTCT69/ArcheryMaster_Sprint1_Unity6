public static class LegacyProgressionAdapterV2
{
    public static void AddCoins(int amount)
    {
        GameServicesV2.Initialize();
        GameServicesV2.Progression.AddCoins(amount);
    }

    public static void AddExperience(int amount)
    {
        GameServicesV2.Initialize();
        GameServicesV2.Progression.AddExperience(amount);
    }

    public static SaveData Load()
    {
        GameServicesV2.Initialize();
        return GameServicesV2.SaveRepository.Load();
    }
}

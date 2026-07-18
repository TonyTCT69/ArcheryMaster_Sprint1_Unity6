public static class GameServicesV2
{
    public static GameEventBusV2 Events { get; private set; }
    public static ISaveRepositoryV2 SaveRepository { get; private set; }
    public static ProgressionServiceV2 Progression { get; private set; }

    public static bool IsInitialized
    {
        get
        {
            return Events != null &&
                   SaveRepository != null &&
                   Progression != null;
        }
    }

    public static void Initialize()
    {
        if (IsInitialized)
            return;

        Events = new GameEventBusV2();
        SaveRepository = new PlayerPrefsSaveRepositoryV2();
        Progression = new ProgressionServiceV2(
            SaveRepository,
            Events
        );
    }

    public static void Shutdown()
    {
        if (Events != null)
            Events.Clear();

        Events = null;
        SaveRepository = null;
        Progression = null;
    }
}

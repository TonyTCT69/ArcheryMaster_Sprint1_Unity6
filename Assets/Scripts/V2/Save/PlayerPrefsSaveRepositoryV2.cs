public sealed class PlayerPrefsSaveRepositoryV2 : ISaveRepositoryV2
{
    public SaveData Load()
    {
        return SaveSystem.Load();
    }

    public void Save(SaveData data)
    {
        SaveSystem.Save(data);
    }

    public void Reset()
    {
        SaveSystem.Reset();
    }
}

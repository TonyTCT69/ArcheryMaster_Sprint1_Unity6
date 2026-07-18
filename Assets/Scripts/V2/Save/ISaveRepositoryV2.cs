public interface ISaveRepositoryV2
{
    SaveData Load();
    void Save(SaveData data);
    void Reset();
}

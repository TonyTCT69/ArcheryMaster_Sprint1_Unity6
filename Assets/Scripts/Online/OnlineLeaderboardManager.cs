using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

public interface ILeaderboardScoreSubmitter
{
    Task<LeaderboardEntry> SubmitBestScoreAsync(int score, object metadata);
}

public sealed class UgsLeaderboardScoreSubmitter : ILeaderboardScoreSubmitter
{
    public Task<LeaderboardEntry> SubmitBestScoreAsync(int score, object metadata) =>
        LeaderboardsService.Instance.AddPlayerScoreAsync(OnlineLeaderboardManager.GlobalBestScoreLeaderboardId,
            score, new AddPlayerScoreOptions { Metadata = metadata });
}

[DefaultExecutionOrder(-5200)]
public sealed class OnlineLeaderboardManager : MonoBehaviour
{
    public const string GlobalBestScoreLeaderboardId = "global_best_score";
    public static OnlineLeaderboardManager Instance { get; private set; }
    public OnlineServiceState State { get; private set; } = OnlineServiceState.NotInitialized;
    public string PlayerId => AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : "";
    private Task initializationTask;
    private Task synchronizationTask;
    private ILeaderboardScoreSubmitter submitter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateInstance()
    {
        if (Instance == null)
        {
            GameObject host = new GameObject("OnlineLeaderboardManager");
            DontDestroyOnLoad(host.AddComponent<OnlineLeaderboardManager>().gameObject);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject); submitter = new UgsLeaderboardScoreSubmitter();
    }

    public Task EnsureReadyAsync()
    {
        if (State == OnlineServiceState.Ready) return Task.CompletedTask;
        if (initializationTask == null || initializationTask.IsCompleted) initializationTask = InitializeInternalAsync();
        return initializationTask;
    }

    private async Task InitializeInternalAsync()
    {
        SaveData save = CurrentSave();
        if (save == null || !save.leaderboardConsentAccepted) return;
        try
        {
            State = OnlineServiceState.Initializing;
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            State = OnlineServiceState.Authenticating;
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            State = OnlineServiceState.Ready;
            await SynchronizePendingAsync();
        }
        catch (Exception ex)
        {
            State = Application.internetReachability == NetworkReachability.NotReachable ? OnlineServiceState.Offline : OnlineServiceState.Failed;
            Debug.LogWarning("UGS leaderboard unavailable: " + ex);
        }
    }

    public async Task SynchronizePendingAsync()
    {
        if (synchronizationTask != null && !synchronizationTask.IsCompleted) { await synchronizationTask; return; }
        synchronizationTask = SynchronizeInternalAsync(); await synchronizationTask;
    }

    private async Task SynchronizeInternalAsync()
    {
        SaveData save = CurrentSave();
        if (State != OnlineServiceState.Ready || save == null || !save.leaderboardConsentAccepted) return;
        int best = Mathf.Max(save.bestScore, save.pendingLeaderboardBestScore);
        if (!LeaderboardRules.ShouldSubmit(best, save.lastSubmittedLeaderboardBestScore)) return;
        LeaderboardMetadata metadata = new LeaderboardMetadata {
            displayName = LeaderboardRules.NormalizeDisplayName(save.playerDisplayName), avatarId = save.selectedAvatarId,
            rank = Mathf.Max(1, save.playerRank), maxLevel = Mathf.Max(1, save.highestLevel),
            bestCombo = Mathf.Max(0, save.bestCombo), clientVersion = Application.version };
        try
        {
            await submitter.SubmitBestScoreAsync(best, metadata);
            save.lastSubmittedLeaderboardBestScore = best; save.pendingLeaderboardBestScore = 0; Persist(save);
        }
        catch (Exception ex)
        {
            save.pendingLeaderboardBestScore = best; Persist(save);
            Debug.LogWarning("Leaderboard score kept pending: " + ex);
        }
    }

    public Task<LeaderboardScoresPage> GetTopAsync(int offset, int limit) =>
        LeaderboardsService.Instance.GetScoresAsync(GlobalBestScoreLeaderboardId,
            new GetScoresOptions { Offset = offset, Limit = limit, IncludeMetadata = true });
    public Task<LeaderboardScores> GetAroundPlayerAsync() =>
        LeaderboardsService.Instance.GetPlayerRangeAsync(GlobalBestScoreLeaderboardId,
            new GetPlayerRangeOptions { RangeLimit = 5, IncludeMetadata = true });
    public Task<LeaderboardEntry> GetPlayerScoreAsync() =>
        LeaderboardsService.Instance.GetPlayerScoreAsync(GlobalBestScoreLeaderboardId,
            new GetPlayerScoreOptions { IncludeMetadata = true });

    public static void NotifyValidatedGameOver(int finalScore)
    {
        SaveData save = CurrentSave();
        if (!LeaderboardRules.IsValidFinalScore(finalScore, finalScore, true, save != null)) return;
        if (finalScore > save.lastSubmittedLeaderboardBestScore)
        { save.pendingLeaderboardBestScore = Mathf.Max(save.pendingLeaderboardBestScore, finalScore); Persist(save); }
        if (save.leaderboardConsentAccepted && Instance != null) _ = Instance.SubmitAfterGameOverAsync();
    }

    private async Task SubmitAfterGameOverAsync() { await EnsureReadyAsync(); await SynchronizePendingAsync(); }
    private void OnApplicationPause(bool paused)
    { if (!paused && CurrentSave()?.leaderboardConsentAccepted == true) _ = SubmitAfterGameOverAsync(); }
    private static SaveData CurrentSave() => GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
    private static void Persist(SaveData save)
    {
        if (GameManager.Instance != null) GameManager.Instance.MutateSave(d => {
            d.pendingLeaderboardBestScore = save.pendingLeaderboardBestScore;
            d.lastSubmittedLeaderboardBestScore = save.lastSubmittedLeaderboardBestScore;
            d.leaderboardConsentAccepted = save.leaderboardConsentAccepted; });
        else SaveSystem.Save(save);
    }
}

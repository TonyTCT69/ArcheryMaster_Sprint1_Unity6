using System;

[Serializable]
public sealed class LeaderboardMetadata
{
    public string displayName = "Joueur";
    public int avatarId;
    public int rank;
    public int maxLevel;
    public int bestCombo;
    public string clientVersion;
}

public enum OnlineServiceState { NotInitialized, Initializing, Authenticating, Ready, Offline, Failed }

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

public static class LeaderboardRules
{
    // 250 points par niveau, avec une marge d'un million de niveaux.
    public const int MaximumPlausibleScore = 250000000;

    public static string NormalizeDisplayName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "Joueur";
        value = value.Trim().Replace("\r", "").Replace("\n", "");
        char[] chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++) if (char.IsControl(chars[i])) chars[i] = ' ';
        value = new string(chars).Trim();
        return value.Length == 0 ? "Joueur" : value.Substring(0, Math.Min(16, value.Length));
    }

    public static bool IsValidFinalScore(int score, int officialScore, bool gameEnded, bool saveReady) =>
        gameEnded && saveReady && score >= 0 && score == officialScore && score <= MaximumPlausibleScore;
    public static bool ShouldSubmit(int best, int submitted) => best > submitted;
    public static int PendingScore(int best, int submitted) => ShouldSubmit(best, submitted) ? best : 0;
}

using System;

/// <summary>Règles pures partagées par le runtime et les tests Editor.</summary>
public static class LeaderboardRules
{
    // 250 points par niveau, avec une marge d'un million de niveaux.
    public const int MaximumPlausibleScore = 250000000;

    public static string NormalizeDisplayName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Joueur";

        value = value.Trim().Replace("\r", "").Replace("\n", "");
        char[] chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (char.IsControl(chars[i]))
                chars[i] = ' ';
        }

        value = new string(chars).Trim();
        return value.Length == 0
            ? "Joueur"
            : value.Substring(0, Math.Min(16, value.Length));
    }

    public static bool IsValidFinalScore(
        int score,
        int officialScore,
        bool gameEnded,
        bool saveReady)
    {
        return gameEnded && saveReady && score >= 0 &&
               score == officialScore && score <= MaximumPlausibleScore;
    }

    public static bool ShouldSubmit(int best, int submitted)
    {
        return best > submitted;
    }

    public static int PendingScore(int best, int submitted)
    {
        return ShouldSubmit(best, submitted) ? best : 0;
    }
}

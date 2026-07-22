using NUnit.Framework;

public sealed class LeaderboardRulesTests
{
    [TestCase(null, "Joueur")]
    [TestCase("  Élodie\r\n", "Élodie")]
    [TestCase("12345678901234567", "1234567890123456")]
    public void NormalizeDisplayName_IsSafeAndLimited(string value, string expected)
    {
        Assert.AreEqual(expected, LeaderboardRules.NormalizeDisplayName(value));
    }

    [Test]
    public void ScoreValidation_RequiresOfficialCompletedRun()
    {
        Assert.IsTrue(LeaderboardRules.IsValidFinalScore(1500, 1500, true, true));
        Assert.IsFalse(LeaderboardRules.IsValidFinalScore(-1, -1, true, true));
        Assert.IsFalse(LeaderboardRules.IsValidFinalScore(1500, 1000, true, true));
        Assert.IsFalse(LeaderboardRules.IsValidFinalScore(1500, 1500, false, true));
        Assert.IsFalse(LeaderboardRules.IsValidFinalScore(LeaderboardRules.MaximumPlausibleScore + 1,
            LeaderboardRules.MaximumPlausibleScore + 1, true, true));
    }

    [TestCase(1000, 0, true, 1000)]
    [TestCase(800, 1000, false, 0)]
    [TestCase(1500, 1000, true, 1500)]
    public void SubmissionDecision_OnlyKeepsStrictlyBetterScore(int best, int submitted,
        bool shouldSubmit, int pending)
    {
        Assert.AreEqual(shouldSubmit, LeaderboardRules.ShouldSubmit(best, submitted));
        Assert.AreEqual(pending, LeaderboardRules.PendingScore(best, submitted));
    }

    [Test]
    public void OldSaveMigration_QueuesExistingBestScore()
    {
        SaveData data = new SaveData { bestScore = 4200 };
        data.SanitizeForV4();
        Assert.AreEqual(4200, data.pendingLeaderboardBestScore);
        Assert.AreEqual(0, data.lastSubmittedLeaderboardBestScore);
    }
}

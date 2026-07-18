public struct CoinsChangedEventV2
{
    public int PreviousValue;
    public int NewValue;

    public CoinsChangedEventV2(int previousValue, int newValue)
    {
        PreviousValue = previousValue;
        NewValue = newValue;
    }
}

public struct PlayerRankChangedEventV2
{
    public int PreviousRank;
    public int NewRank;

    public PlayerRankChangedEventV2(int previousRank, int newRank)
    {
        PreviousRank = previousRank;
        NewRank = newRank;
    }
}

public struct DuelFinishedEventV2
{
    public bool PlayerWon;
    public int PlayerScore;
    public int OpponentScore;

    public DuelFinishedEventV2(
        bool playerWon,
        int playerScore,
        int opponentScore)
    {
        PlayerWon = playerWon;
        PlayerScore = playerScore;
        OpponentScore = opponentScore;
    }
}

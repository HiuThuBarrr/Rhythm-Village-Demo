public static class GameSession
{
    public static string SelectedNpcId;
    public static string SelectedSongId;
    public static bool IsHardMode;
    public static string SelectedChartPath;
    public static int MinScoreToPass;

    public static int Score;
    public static int Perfect;
    public static int Good;
    public static int Miss;
    public static int MaxCombo;

    public static bool IsStagePassed;
    public static bool IsReplay;
    public static bool IsReturningFromBattle;

    public static void ResetMatchStats()
    {
        Score = 0;
        Perfect = 0;
        Good = 0;
        Miss = 0;
        MaxCombo = 0;
        IsStagePassed = false;
    }
}
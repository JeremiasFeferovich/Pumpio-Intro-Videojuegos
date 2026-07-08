public enum Difficulty
{
    Easy,
    Normal,
    Hard
}

public static class GameSettings
{
    public static Difficulty SelectedDifficulty { get; set; } = Difficulty.Normal;
    public static int SelectedLevel { get; set; } = 0;
}

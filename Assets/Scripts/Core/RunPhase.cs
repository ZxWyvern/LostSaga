namespace LostInFolds.Core
{
    /// <summary>
    /// Top-level states for the Lost in Folds MVP game and run loop.
    /// </summary>
    public enum RunPhase
    {
        Menu = 0,
        OpeningStory = 1,
        Village = 2,
        Forward = 3,
        Chase = 4,
        Extracted = 5,
        Failed = 6,
        ClosingStory = 7
    }
}

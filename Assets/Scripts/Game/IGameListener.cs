namespace DTTR.Game
{
    /// <summary>
    /// Receives game events from <see cref="GameEngine"/>. The circle passed in is still valid
    /// during the call, and is recycled straight after it returns.
    /// </summary>
    public interface IGameListener
    {
        void OnCircleSpawned(Circle circle);
        void OnCircleTapped(Circle circle, int points);
        void OnCircleExpired(Circle circle);
        /// <summary>Removed by the game itself (revive, fairness), not by the player.</summary>
        void OnCircleCleared(Circle circle);
        void OnScoreChanged(int score);
        void OnLevelChanged(int level);
        void OnGameOver(Circle redCircle);
        /// <summary>A red was touched while the shield was up: the red is removed and the run continues.</summary>
        void OnShieldUsed(Circle redCircle);
    }
}

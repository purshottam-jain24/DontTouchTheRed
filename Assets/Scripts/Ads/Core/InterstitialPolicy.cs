namespace DTTR.Ads
{
    /// <summary>
    /// When an interstitial may be shown (spec section 7): only after a game ends, at most once
    /// every 3 games and 2 minutes, and never during the player's first session of the day.
    /// </summary>
    public sealed class InterstitialPolicy
    {
        public int MinGamesBetween = 3;
        public double MinSecondsBetween = 120;

        /// <param name="gamesSinceLast">Games finished since the last interstitial (or ever, if none).</param>
        /// <param name="secondsSinceLast">Seconds since the last interstitial (large if none).</param>
        /// <param name="firstSessionToday">True if this app session is the first one today.</param>
        public bool ShouldShow(int gamesSinceLast, double secondsSinceLast, bool firstSessionToday) =>
            !firstSessionToday &&
            gamesSinceLast >= MinGamesBetween &&
            secondsSinceLast >= MinSecondsBetween;
    }
}

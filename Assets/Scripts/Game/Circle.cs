namespace DTTR.Game
{
    public enum CircleKind : byte { Green, Blue, Red }

    /// <summary>
    /// One circle in the play area. Instances are pooled by <see cref="GameEngine"/> and reused,
    /// so never keep a reference after the circle is removed.
    /// Coordinates are in dp, origin at the play area's bottom-left, y up.
    /// </summary>
    public sealed class Circle
    {
        /// <summary>Fixed index in the engine's pool.</summary>
        public readonly int Slot;

        public bool Active;
        public CircleKind Kind;
        public float X, Y, Radius;
        public float AgeMs, LifetimeMs;

        public Circle(int slot) { Slot = slot; }

        public bool IsSafe => Kind != CircleKind.Red;

        /// <summary>1 when just spawned, 0 when about to disappear.</summary>
        public float Remaining01 => LifetimeMs <= 0f ? 0f : 1f - AgeMs / LifetimeMs;
    }
}

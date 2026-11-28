using DTTR.Game;
using TMPro;
using UnityEngine;

namespace DTTR.UI
{
    /// <summary>Design tokens from the spec (section 2). All UI sizes are in dp.</summary>
    public static class Theme
    {
        public static readonly Color Background = Hex(0x0E1116);
        public static readonly Color PlayArea = Hex(0x12161C);
        public static readonly Color Surface = Hex(0x171B22);
        public static readonly Color Border = Hex(0x252B35);
        public static readonly Color TextPrimary = Hex(0xE8EAED);
        public static readonly Color TextSecondary = Hex(0x9AA3AF);
        public static readonly Color Green = Hex(0x3DDC84);
        public static readonly Color Blue = Hex(0x4C8DFF);
        public static readonly Color Red = Hex(0xFF4D4F);
        public static readonly Color RedText = Hex(0xFF8A8C);
        /// <summary>Text and icons on a coloured circle or green button.</summary>
        public static readonly Color OnColor = Hex(0x0E1116);

        // Radii
        public const float RadiusIconButton = 14f;
        public const float RadiusCard = 20f;
        public const float RadiusButton = 20f;
        public const float RadiusPanel = 28f;

        // Type sizes
        public const float ScoreSize = 64f;
        public const float FinalScoreSize = 96f;
        public const float LabelSize = 12f;
        public const float LabelSpacing = 12f; // TMP character spacing units (em/100)

        public static Color ForKind(CircleKind kind) =>
            kind == CircleKind.Green ? Green : kind == CircleKind.Blue ? Blue : Red;

        public static Color ForPhase(Phase phase) =>
            phase == Phase.Beginner ? Green : phase == Phase.Intermediate ? Blue : RedText;

        public static string PhaseName(Phase phase) =>
            phase == Phase.Beginner ? "BEGINNER" : phase == Phase.Intermediate ? "INTERMEDIATE" : "EXPERT";

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Color Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }

    /// <summary>Bundled fonts (TextMeshPro assets generated from the TTFs by the editor setup).</summary>
    public static class Fonts
    {
        public static TMP_FontAsset Heading;   // Space Grotesk Bold
        public static TMP_FontAsset Body;      // Inter Regular
        public static TMP_FontAsset Medium;    // Inter Medium
        public static TMP_FontAsset SemiBold;  // Inter SemiBold

        // Play mode runs without a domain reload, so clear statics at the start of each session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Heading = Body = Medium = SemiBold = null;
        }

        public static void Load()
        {
            if (Heading != null) return;
            TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
            Heading = Resources.Load<TMP_FontAsset>("Fonts/SpaceGrotesk-Bold SDF") ?? fallback;
            Body = Resources.Load<TMP_FontAsset>("Fonts/Inter-Regular SDF") ?? fallback;
            Medium = Resources.Load<TMP_FontAsset>("Fonts/Inter-Medium SDF") ?? Body;
            SemiBold = Resources.Load<TMP_FontAsset>("Fonts/Inter-SemiBold SDF") ?? Medium;
            if (Heading == null || Body == null)
                Debug.LogError("Fonts missing. Run Tools ▸ Don't Touch the Red ▸ Set Up Project.");
        }
    }
}

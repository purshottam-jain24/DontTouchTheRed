using UnityEngine;

namespace DTTR.Presentation
{
    /// <summary>
    /// Generates the few shapes the game needs (discs, rings, glows, rounded panels, a cross)
    /// once at startup, so there are no image files to manage and everything stays crisp.
    /// </summary>
    public static class SpriteFactory
    {
        public static Sprite Disc { get; private set; }
        public static Sprite Ring { get; private set; }       // thin annulus, for countdown and ripples
        public static Sprite RingThick { get; private set; }  // ≈3 dp at 32 dp, for small ring icons
        public static Sprite Glow { get; private set; }       // soft radial falloff
        public static Sprite Cross { get; private set; }      // ✕ mark
        public static Sprite Rounded { get; private set; }    // 9-sliced rounded rect; see UIFactory.SetRadius
        public static Sprite RoundedOutline { get; private set; }

        public const int RoundedRadiusPx = 64;
        const int DiscSize = 256;

        // The project enters Play mode without a domain reload, so statics survive between sessions. Start clean.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Disc = Ring = RingThick = Glow = Cross = Rounded = RoundedOutline = null;
        }

        public static void Init()
        {
            if (Disc != null) return;
            Disc = MakeRadial("Disc", DiscSize, (d, r) => Coverage(r - d));
            Ring = MakeRadial("Ring", DiscSize, (d, r) =>
            {
                float thickness = DiscSize * 0.022f; // ≈2 dp when drawn at ~92 dp
                return Mathf.Min(Coverage(r - d), Coverage(d - (r - thickness)));
            });
            RingThick = MakeRadial("RingThick", 128, (d, r) =>
            {
                float thickness = 128 * 0.10f;
                return Mathf.Min(Coverage(r - d), Coverage(d - (r - thickness)));
            });
            Glow = MakeRadial("Glow", 128, (d, r) =>
            {
                float t = Mathf.Clamp01(d / r);
                float g = Mathf.Exp(-t * t * 4.5f);
                return g * Coverage(r - d);
            });
            Cross = MakeCross("Cross", 128);
            Rounded = MakeRounded("Rounded", RoundedRadiusPx, 0f);
            RoundedOutline = MakeRounded("RoundedOutline", RoundedRadiusPx, 2.3f);
        }

        // Anti-aliased edge: 1 px soft transition.
        static float Coverage(float signedDistance) => Mathf.Clamp01(signedDistance + 0.5f);

        delegate float Shape(float distanceFromCentre, float radius);

        static Sprite MakeRadial(string name, int size, Shape shape)
        {
            var tex = NewTexture(name, size, size);
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c, dy = y - c;
                    float a = shape(Mathf.Sqrt(dx * dx + dy * dy), r);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f + 0.5f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeCross(string name, int size)
        {
            var tex = NewTexture(name, size, size);
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float arm = size * 0.40f;       // half-length of each stroke
            float half = size * 0.075f;     // half stroke width
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c, dy = y - c;
                    float d = Mathf.Min(SegmentDistance(dx, dy, arm, 1f), SegmentDistance(dx, dy, arm, -1f));
                    float a = Coverage(half - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f + 0.5f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // Distance from (x, y) to a diagonal segment through the origin, with round caps.
        static float SegmentDistance(float x, float y, float halfLength, float slope)
        {
            const float inv = 0.70710678f;
            float ux = inv, uy = inv * slope;
            float t = Mathf.Clamp(x * ux + y * uy, -halfLength, halfLength);
            float px = x - ux * t, py = y - uy * t;
            return Mathf.Sqrt(px * px + py * py);
        }

        /// <summary>Rounded square for 9-slicing; outline &gt; 0 draws only a border of that width.</summary>
        static Sprite MakeRounded(string name, int radius, float outline)
        {
            int size = radius * 2 + 2;
            var tex = NewTexture(name, size, size);
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float inner = c - radius; // half-size of the flat middle
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x - c) - inner, 0f);
                    float qy = Mathf.Max(Mathf.Abs(y - c) - inner, 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy); // distance from the rounded core
                    float a = Coverage(radius - d);
                    if (outline > 0f) a = Mathf.Min(a, Coverage(d - (radius - outline)));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f + 0.5f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static Texture2D NewTexture(string name, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            return tex;
        }
    }
}

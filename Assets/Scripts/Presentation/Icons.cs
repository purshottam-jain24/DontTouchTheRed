using UnityEngine;

namespace DTTR.Presentation
{
    /// <summary>
    /// UI icons drawn from distance functions on a 24-unit grid (like common line-icon sets),
    /// with 2-unit strokes. Generated once at startup, white, tinted by the Image colour.
    /// </summary>
    public static class Icons
    {
        public static Sprite Play, Gear, ChevronLeft, ChevronRight, Home, Share;
        public static Sprite Speaker, SpeakerOff, Vibrate, VibrateOff, Restart;
        public static Sprite Calendar, Lock, Target, Check, Trophy, Shield;

        const int Size = 96;      // texture size; icons are drawn at 20–28 dp
        const float Half = 1.0f;  // half stroke width in grid units

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Play = Gear = ChevronLeft = ChevronRight = Home = Share = null;
            Speaker = SpeakerOff = Vibrate = VibrateOff = Restart = null;
            Calendar = Lock = Target = Check = Trophy = Shield = null;
        }

        delegate float Field(float x, float y);

        public static void Init()
        {
            if (Play != null) return;

            Play = MakeFilled("Play", (x, y) => Triangle(x, y, 7f, 4.5f, 7f, 19.5f, 19.5f, 12f) - 1.2f);

            Gear = Make("Gear", (x, y) =>
            {
                float d = Mathf.Min(Ring(x, y, 12f, 12f, 6.2f), Ring(x, y, 12f, 12f, 2.6f));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                    d = Mathf.Min(d, Seg(x, y, 12f + cx * 6.5f, 12f + cy * 6.5f, 12f + cx * 9.2f, 12f + cy * 9.2f) - 0.7f);
                }
                return d;
            });

            ChevronLeft = Make("ChevronLeft", (x, y) => Poly(x, y, 15f, 6f, 9f, 12f, 15f, 18f));
            ChevronRight = Make("ChevronRight", (x, y) => Poly(x, y, 9f, 6f, 15f, 12f, 9f, 18f));

            Home = Make("Home", (x, y) => Mathf.Min(
                Mathf.Min(Poly(x, y, 3f, 10.5f, 12f, 3.5f, 21f, 10.5f), Poly(x, y, 5.5f, 9f, 5.5f, 20.5f, 18.5f, 20.5f, 18.5f, 9f)),
                Poly(x, y, 10f, 20.5f, 10f, 14.5f, 14f, 14.5f, 14f, 20.5f)));

            Share = Make("Share", (x, y) =>
            {
                float d = Mathf.Min(Ring(x, y, 18f, 5f, 3f), Mathf.Min(Ring(x, y, 6f, 12f, 3f), Ring(x, y, 18f, 19f, 3f)));
                d = Mathf.Min(d, Seg(x, y, 8.6f, 13.5f, 15.4f, 17.5f));
                return Mathf.Min(d, Seg(x, y, 15.4f, 6.5f, 8.6f, 10.5f));
            });

            Speaker = Make("Speaker", (x, y) => Mathf.Min(SpeakerBody(x, y),
                Mathf.Min(Arc(x, y, 12f, 12f, 5f, 45f), Arc(x, y, 12f, 12f, 9.5f, 45f))));
            SpeakerOff = Make("SpeakerOff", (x, y) => Mathf.Min(SpeakerBody(x, y),
                Mathf.Min(Seg(x, y, 16f, 9f, 22f, 15f), Seg(x, y, 22f, 9f, 16f, 15f))));

            Vibrate = Make("Vibrate", (x, y) => Mathf.Min(Phone(x, y),
                Mathf.Min(Poly(x, y, 3.5f, 8f, 1.8f, 10f, 3.5f, 12f, 1.8f, 14f, 3.5f, 16f),
                          Poly(x, y, 20.5f, 8f, 22.2f, 10f, 20.5f, 12f, 22.2f, 14f, 20.5f, 16f))));
            VibrateOff = Make("VibrateOff", (x, y) => Mathf.Min(Phone(x, y), Seg(x, y, 3f, 3f, 21f, 21f)));

            Restart = Make("Restart", (x, y) => Mathf.Min(
                ArcRange(x, y, 12f, 12f, 8f, -150f, 150f),
                Poly(x, y, 3.2f, 4.5f, 3.6f, 9.2f, 8.3f, 8.8f)));

            InitRetentionIcons();
        }

        static void InitRetentionIcons()
        {
            Calendar = Make("Calendar", (x, y) => Mathf.Min(
                Mathf.Min(RoundRect(x, y, 12f, 13f, 9f, 8.5f, 2f), Seg(x, y, 3f, 10f, 21f, 10f)),
                Mathf.Min(Seg(x, y, 8f, 2.5f, 8f, 6f), Seg(x, y, 16f, 2.5f, 16f, 6f))));

            Lock = Make("Lock", (x, y) => Mathf.Min(
                RoundRect(x, y, 12f, 16f, 7f, 5f, 2f),
                Mathf.Min(ArcRange(x, y, 12f, 7f, 4.5f, -180f, 0f),
                          Mathf.Min(Seg(x, y, 7.5f, 7f, 7.5f, 11f), Seg(x, y, 16.5f, 7f, 16.5f, 11f)))));

            Target = Make("Target", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 9.5f),
                Mathf.Min(Ring(x, y, 12f, 12f, 5.5f), Ring(x, y, 12f, 12f, 1.6f))));

            Shield = Make("Shield", (x, y) => Poly(x, y, 12f, 2.5f, 20f, 5.5f, 20f, 11.5f, 12f, 21.5f, 4f, 11.5f, 4f, 5.5f, 12f, 2.5f));

            Check = Make("Check", (x, y) => Poly(x, y, 4.5f, 12.5f, 9.5f, 17.5f, 19.5f, 6.5f));

            Trophy = Make("Trophy", (x, y) =>
            {
                // Cup, handles, stem and base.
                float cup = Mathf.Min(ArcRange(x, y, 12f, 9f, 6f, 0f, 180f), Seg(x, y, 6f, 3.5f, 18f, 3.5f));
                cup = Mathf.Min(cup, Mathf.Min(Seg(x, y, 6f, 3.5f, 6f, 9f), Seg(x, y, 18f, 3.5f, 18f, 9f)));
                // atan2 gives -180..180, so the left handle's 90..270 arc is split in two.
                float left = Mathf.Min(ArcRange(x, y, 6f, 7f, 2.6f, 90f, 180f), ArcRange(x, y, 6f, 7f, 2.6f, -180f, -90f));
                float handles = Mathf.Min(left, ArcRange(x, y, 18f, 7f, 2.6f, -90f, 90f));
                float stem = Mathf.Min(Seg(x, y, 12f, 15f, 12f, 19f), Seg(x, y, 7.5f, 20.5f, 16.5f, 20.5f));
                return Mathf.Min(cup, Mathf.Min(handles, stem));
            });
        }

        /// <summary>Distance to the outline of a rounded rectangle (centre, half sizes, corner radius).</summary>
        static float RoundRect(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x - cx) - hw + r;
            float qy = Mathf.Abs(y - cy) - hh + r;
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return Mathf.Abs(outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r);
        }

        static float SpeakerBody(float x, float y) => Poly(x, y, 11f, 5f, 6f, 9f, 2.5f, 9f, 2.5f, 15f, 6f, 15f, 11f, 19f, 11f, 5f);

        // Phone outline: 8×14 at (8,5), corner radius 1.5.
        static float Phone(float x, float y) => RoundRect(x, y, 12f, 12f, 4f, 7f, 1.5f);

        // ── Distance helpers (grid units, y down like SVG) ─────

        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy));
            float dx = px - ax - vx * t, dy = py - ay - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float Poly(float x, float y, params float[] p)
        {
            float d = float.MaxValue;
            for (int i = 0; i + 3 < p.Length; i += 2)
                d = Mathf.Min(d, Seg(x, y, p[i], p[i + 1], p[i + 2], p[i + 3]));
            return d;
        }

        static float Ring(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
        }

        /// <summary>Arc on the right side of a circle, ±halfAngle degrees from horizontal.</summary>
        static float Arc(float x, float y, float cx, float cy, float r, float halfAngle) =>
            ArcRange(x, y, cx, cy, r, -halfAngle, halfAngle);

        /// <summary>Arc from a0 to a1 degrees (0 = right, positive = down, as in SVG).</summary>
        static float ArcRange(float x, float y, float cx, float cy, float r, float a0, float a1)
        {
            float dx = x - cx, dy = y - cy;
            float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (a >= a0 && a <= a1) return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
            float e0x = cx + Mathf.Cos(a0 * Mathf.Deg2Rad) * r, e0y = cy + Mathf.Sin(a0 * Mathf.Deg2Rad) * r;
            float e1x = cx + Mathf.Cos(a1 * Mathf.Deg2Rad) * r, e1y = cy + Mathf.Sin(a1 * Mathf.Deg2Rad) * r;
            float d0 = Mathf.Sqrt((x - e0x) * (x - e0x) + (y - e0y) * (y - e0y));
            float d1 = Mathf.Sqrt((x - e1x) * (x - e1x) + (y - e1y) * (y - e1y));
            return Mathf.Min(d0, d1);
        }

        /// <summary>Signed distance to a triangle (negative inside).</summary>
        static float Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d = Mathf.Min(Seg(x, y, ax, ay, bx, by), Mathf.Min(Seg(x, y, bx, by, cx, cy), Seg(x, y, cx, cy, ax, ay)));
            float s1 = (bx - ax) * (y - ay) - (by - ay) * (x - ax);
            float s2 = (cx - bx) * (y - by) - (cy - by) * (x - bx);
            float s3 = (ax - cx) * (y - cy) - (ay - cy) * (x - cx);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        }

        // ── Rasterising ────────────────────────────────────────

        /// <summary>Stroked icon: field is the distance to the centre line.</summary>
        static Sprite Make(string name, Field f) => Raster(name, (x, y) => f(x, y) - Half);

        /// <summary>Filled icon: field is a signed distance (negative inside).</summary>
        static Sprite MakeFilled(string name, Field f) => Raster(name, f);

        static Sprite Raster(string name, Field signed)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[Size * Size];
            const float unitsPerPx = 24f / Size;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float gx = (x + 0.5f) * unitsPerPx;
                    float gy = 24f - (y + 0.5f) * unitsPerPx; // texture rows go up; the grid goes down
                    float d = signed(gx, gy) / unitsPerPx;    // in pixels
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255f + 0.5f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}

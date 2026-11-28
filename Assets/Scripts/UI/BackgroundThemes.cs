using System.Collections.Generic;
using DTTR.Game;
using UnityEngine;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>Which background colour a themed image uses.</summary>
    public enum ThemeRole { Background, PlayArea }

    /// <summary>
    /// Background themes (spec section 6). They change only the app background and play-area
    /// colours; circles, cards and text stay the same. Images register once and are recoloured
    /// whenever the theme changes.
    /// </summary>
    public static class BackgroundThemes
    {
        static readonly Color[] Backgrounds =
        {
            Hex(0x0E1116), // Midnight
            Hex(0x17191D), // Graphite
            Hex(0x0B1511), // Forest
            Hex(0x0A1222), // Ocean
        };

        static readonly Color[] PlayAreas =
        {
            Hex(0x12161C),
            Hex(0x1E2126),
            Hex(0x101E17),
            Hex(0x0F1A2E),
        };

        struct Entry { public Graphic Graphic; public ThemeRole Role; public float Alpha; }

        static readonly List<Entry> Entries = new List<Entry>();
        static int _current;

        public static int Current => _current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Entries.Clear();
            _current = 0;
        }

        public static Color BackgroundOf(int index) => Backgrounds[Clamp(index)];
        public static Color PlayAreaOf(int index) => PlayAreas[Clamp(index)];

        /// <summary>Registers a graphic to follow the theme, and colours it now.</summary>
        public static T Register<T>(T graphic, ThemeRole role, float alpha = 1f) where T : Graphic
        {
            Entries.Add(new Entry { Graphic = graphic, Role = role, Alpha = alpha });
            Paint(Entries[Entries.Count - 1]);
            return graphic;
        }

        public static void Apply(int index)
        {
            _current = Clamp(index);
            for (int i = 0; i < Entries.Count; i++) Paint(Entries[i]);
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = Backgrounds[_current];
        }

        static void Paint(Entry e)
        {
            if (e.Graphic == null) return;
            Color c = e.Role == ThemeRole.Background ? Backgrounds[_current] : PlayAreas[_current];
            c.a = e.Alpha;
            e.Graphic.color = c;
        }

        static int Clamp(int i) => i < 0 || i >= ThemeUnlocks.Count ? 0 : i;

        static Color Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}

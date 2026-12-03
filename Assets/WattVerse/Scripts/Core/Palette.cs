using UnityEngine;

namespace WattVerse
{
    // ART BIBLE — "Pixel Isles"
    // Style: chunky 16px pixel islands — bright grass terraces on a teal sea, 1px dark outlines,
    //        buildings with a single highlight pixel row; UI is beveled blue pixel slabs with white shadowed text.
    // Palette: below. Every color in the project reads from here.
    // Mood: sunny midday over a calm sea; heat reads orange-red, cooling reads ice-cyan, money green, power yellow, research blue.
    public static class Palette
    {
        // world
        public static readonly Color Sea = Hex("3BB3A4");
        public static readonly Color SeaLight = Hex("6FD6C0");
        public static readonly Color SeaDark = Hex("2A8C86");
        public static readonly Color Grass = Hex("79C850");
        public static readonly Color GrassLight = Hex("9BDD6A");
        public static readonly Color GrassDark = Hex("57A23B");
        public static readonly Color Dirt = Hex("9A5A32");
        public static readonly Color DirtDark = Hex("6B3A22");
        public static readonly Color Pine = Hex("2F8A4E");
        public static readonly Color PineDark = Hex("1E5E3C");
        public static readonly Color Rock = Hex("4A4F6A");
        public static readonly Color RockLight = Hex("6E7594");
        public static readonly Color Outline = Hex("1E2638");

        // ui
        public static readonly Color UI = Hex("4C78B5");
        public static readonly Color UILight = Hex("6C98D4");
        public static readonly Color UIDark = Hex("2E4A7A");
        public static readonly Color UIDeep = Hex("1F3157");
        public static readonly Color Text = Hex("FFFFFF");
        public static readonly Color TextDim = Hex("C3D3EE");
        public static readonly Color Shadow = Hex("1E2638");

        // resources / states
        public static readonly Color Power = Hex("FFD447");
        public static readonly Color Research = Hex("5AB8FF");
        public static readonly Color Money = Hex("3DDC6A");
        public static readonly Color Heat = Hex("FF5A3C");
        public static readonly Color Warm = Hex("FF9A3C");
        public static readonly Color Cool = Hex("8EE8FF");
        public static readonly Color Danger = Hex("FF2E63");
        public static readonly Color Purple = Hex("B07CFF");
        public static readonly Color White = Hex("F4F7FF");
        public static readonly Color Metal = Hex("B8C2D6");
        public static readonly Color MetalDark = Hex("7A859E");
        public static readonly Color Brick = Hex("C2643A");

        public static Color WithA(this Color c, float a) { c.a = a; return c; }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}

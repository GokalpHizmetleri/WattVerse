using System.Collections.Generic;
using UnityEngine;
using static WattVerse.Palette;

namespace WattVerse
{
    // All pixel art in the game is drawn here, in code, at 16x16 (icons 12x12).
    public static class SpriteLib
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // play mode without domain reload keeps statics alive: drop sprites destroyed with the last session
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear();
        static Color K => Outline;

        // ---------------------------------------------------------------- buildings
        public static int Frames(string key)
        {
            switch (key)
            {
                case "wind": case "fan": return 4;
                case "furnace": case "fusion": case "zero": case "lab": case "booster": return 2;
                default: return 1;
            }
        }

        public static Sprite Building(string key, int variant, int frame)
        {
            frame %= Frames(key);
            string ck = $"b:{key}:{variant}:{frame}";
            if (cache.TryGetValue(ck, out var s)) return s;
            var c = new PixelCanvas(16, 16);
            switch (key)
            {
                case "wind": Wind(c, frame); break;
                case "solar": Solar(c); break;
                case "furnace": Furnace(c, frame); break;
                case "geo": Geo(c); break;
                case "fusion": Fusion(c, frame); break;
                case "zero": Zero(c, frame); break;
                case "fan": Fan(c, frame); break;
                case "tower": Tower(c, variant); break;
                case "tank": Tank(c, variant); break;
                case "pipe": Pipe(c, variant); break;
                case "battery": Battery(c, variant); break;
                case "office": Office(c, variant); break;
                case "lab": Lab(c, variant, frame); break;
                case "booster": Booster(c, variant, frame); break;
                default: c.Rect(3, 3, 12, 12, Danger); break;
            }
            c.Outline(K);
            s = c.ToSprite();
            s.name = ck;
            cache[ck] = s;
            return s;
        }

        public static Sprite ForComp(CompDef d, int frame = 0) => Building(d.Sprite, d.Variant, frame);

        static void Wind(PixelCanvas c, int f)
        {
            c.Rect(7, 6, 8, 13, White); c.VLine(8, 6, 13, Metal);
            c.Rect(5, 13, 10, 14, MetalDark); c.HLine(6, 9, 13, Metal);
            float cx = 7.5f, cy = 4.5f;
            for (int k = 0; k < 3; k++)
            {
                float a = (f * 30f + k * 120f) * Mathf.Deg2Rad;
                int ex = Mathf.RoundToInt(cx + Mathf.Sin(a) * 5.4f - 0.5f), ey = Mathf.RoundToInt(cy - Mathf.Cos(a) * 5.4f - 0.5f);
                c.Line(7, 4, ex, ey, White);
            }
            c.Rect(7, 4, 8, 5, Metal); c.Set(7, 4, White);
        }

        static void Solar(PixelCanvas c)
        {
            c.VLine(4, 11, 13, MetalDark); c.VLine(11, 11, 13, MetalDark);
            c.Rect(3, 13, 12, 14, Metal);
            var panel = Hex("1B2A55"); var line = Hex("3D63A8");
            c.Rect(1, 4, 14, 11, panel);
            for (int x = 4; x <= 11; x += 4) c.VLine(x, 4, 11, line);
            c.HLine(1, 14, 7, line);
            c.HLine(1, 5, 4, UILight); c.Set(1, 5, UILight); c.Set(6, 4, UILight);
        }

        static void Furnace(PixelCanvas c, int f)
        {
            var mortar = Hex("8E4526");
            c.Rect(9, 1, 11, 6, MetalDark); c.HLine(8, 12, 1, Metal);
            c.Rect(2, 6, 13, 14, Brick);
            c.HLine(2, 13, 9, mortar); c.HLine(2, 13, 12, mortar);
            c.Set(5, 7, mortar); c.Set(10, 7, mortar); c.Set(4, 10, mortar); c.Set(11, 11, mortar); c.Set(7, 13, mortar);
            c.HLine(2, 13, 6, Hex("D9845A"));
            c.Rect(4, 10, 8, 14, Hex("3A1E14"));
            if (f == 0) { c.HLine(5, 7, 13, Heat); c.Set(5, 12, Warm); c.Set(6, 12, Power); c.Set(7, 11, Warm); c.Set(6, 11, Heat); }
            else { c.HLine(5, 7, 13, Warm); c.Set(6, 12, Warm); c.Set(7, 12, Power); c.Set(5, 11, Heat); c.Set(6, 10, Warm); }
        }

        static void Geo(PixelCanvas c)
        {
            for (int y = 2; y <= 14; y++)
            {
                int hw = Mathf.RoundToInt(3f + Mathf.Abs(y - 9f) * 0.42f);
                int x0 = 8 - hw, x1 = 7 + hw;
                c.HLine(x0, x1, y, Metal);
                c.Set(x0, y, White); c.Set(x1, y, MetalDark);
            }
            c.HLine(4, 11, 2, White);
            int w4 = Mathf.RoundToInt(3f + 5 * 0.42f);
            c.HLine(8 - w4, 7 + w4, 4, Heat);
            c.HLine(5, 10, 14, MetalDark);
            c.Rect(7, 11, 8, 14, Hex("3A4560"));
        }

        static void Fusion(PixelCanvas c, int f)
        {
            c.Disc(8f, 11f, 6.5f, Metal, 11);
            c.Set(4, 7, White); c.Set(5, 6, White); c.Set(6, 5, White);
            c.Rect(1, 11, 14, 14, MetalDark); c.HLine(1, 14, 11, Metal);
            c.HLine(3, 12, 13, Hex("3A4560"));
            Color core = f == 0 ? Cool : Purple;
            c.Disc(8f, 8.5f, 2.4f, core);
            c.Set(7, 8, White);
            c.Set(3, 12, Power); c.Set(12, 12, f == 0 ? Power : Heat);
        }

        static void Zero(PixelCanvas c, int f)
        {
            var dark = Hex("6B45B8"); var light = Hex("D3B5FF");
            c.Rect(4, 12, 11, 14, UIDeep); c.HLine(3, 12, 12, dark);
            int b = f;
            int[] hw = { 1, 2, 3, 4, 4, 3, 3, 2, 1, 1 };
            for (int i = 0; i < hw.Length; i++)
            {
                int y = 1 + i + b;
                c.HLine(8 - hw[i], 7 + hw[i], y, Purple);
                c.HLine(8 - hw[i], 7, y, light);
            }
            c.VLine(7, 2 + b, 6 + b, White);
            c.Set(8, 12, Cool);
        }

        static void Fan(PixelCanvas c, int f)
        {
            c.Rect(1, 2, 14, 13, Metal); c.HLine(1, 14, 2, White); c.HLine(1, 14, 13, MetalDark);
            c.Rect(2, 14, 4, 14, MetalDark); c.Rect(11, 14, 13, 14, MetalDark);
            c.Disc(8f, 8f, 5.3f, Hex("3A4560"));
            for (int k = 0; k < 4; k++)
            {
                float a = (f * 22.5f + k * 90f) * Mathf.Deg2Rad;
                int ex = Mathf.RoundToInt(7.5f + Mathf.Sin(a) * 4.2f), ey = Mathf.RoundToInt(7.5f - Mathf.Cos(a) * 4.2f);
                c.Line(7, 7, ex, ey, Cool);
            }
            c.Rect(7, 7, 8, 8, White);
        }

        static void Tower(PixelCanvas c, int v)
        {
            Color body = v == 1 ? Metal : v == 2 ? Hex("BDEFFF") : Purple;
            Color acc = v == 1 ? Hex("5AB8FF") : v == 2 ? Cool : Hex("6B45B8");
            c.Rect(3, 3, 12, 14, body);
            c.Rect(2, 1, 13, 2, acc);
            for (int y = 5; y <= 11; y += 2) c.HLine(4, 11, y, acc);
            c.VLine(3, 3, 14, White.WithA(1f));
            c.Rect(6, 12, 9, 14, Hex("3A4560"));
            if (v == 3) { c.Set(7, 7, White); c.Set(8, 9, Cool); }
        }

        static void Tank(PixelCanvas c, int v)
        {
            Color liquid = v == 0 ? Cool : v == 1 ? Research : Money;
            c.Rect(3, 3, 12, 14, Metal); c.Erase(3, 3); c.Erase(12, 3);
            c.VLine(4, 4, 13, White);
            c.HLine(3, 12, 5, MetalDark); c.HLine(3, 12, 12, MetalDark);
            c.Rect(6, 6, 9, 11, liquid); c.VLine(6, 6, 11, White.WithA(1f));
            c.Rect(7, 1, 8, 2, MetalDark);
        }

        static void Pipe(PixelCanvas c, int v)
        {
            Color acc = v == 0 ? Warm : v == 1 ? Cool : Purple;
            c.Rect(0, 6, 15, 9, Metal); c.Rect(6, 0, 9, 15, Metal);
            c.HLine(0, 15, 6, White); c.VLine(6, 0, 15, White);
            c.HLine(0, 15, 9, MetalDark); c.VLine(9, 0, 15, MetalDark);
            c.Rect(4, 4, 11, 11, acc);
            c.HLine(4, 11, 4, White.WithA(1f));
            c.Set(5, 5, Outline); c.Set(10, 5, Outline); c.Set(5, 10, Outline); c.Set(10, 10, Outline);
        }

        static void Battery(PixelCanvas c, int v)
        {
            Color[] bodies = { Hex("3DDC6A"), Hex("2FB5A8"), Hex("FFD447"), Hex("B07CFF"), Hex("2A2F45") };
            Color body = bodies[Mathf.Clamp(v, 0, 4)];
            c.Rect(6, 2, 9, 3, MetalDark);
            c.Rect(4, 4, 11, 14, body);
            c.VLine(5, 5, 13, Color.Lerp(body, White, 0.45f));
            c.HLine(4, 11, 4, Color.Lerp(body, White, 0.3f));
            Color bolt = v == 2 ? White : Power;
            c.Set(9, 6, bolt); c.Set(8, 7, bolt); c.Set(7, 8, bolt); c.HLine(6, 9, 9, bolt); c.Set(8, 10, bolt); c.Set(7, 11, bolt); c.Set(6, 12, bolt);
        }

        static void Office(PixelCanvas c, int v)
        {
            var win = Hex("1B2A55"); var glass = Hex("8FB7E8");
            switch (v)
            {
                case 0:
                    c.Rect(2, 7, 13, 14, Hex("E8E0C8"));
                    c.Rect(1, 6, 14, 7, Brick);
                    for (int x = 4; x <= 10; x += 3) { c.Rect(x, 9, x + 1, 10, win); }
                    c.Rect(7, 12, 8, 14, DirtDark);
                    c.Rect(5, 2, 10, 5, Money); c.VLine(7, 2, 5, Outline); c.Set(6, 3, Outline); c.Set(8, 4, Outline);
                    break;
                case 1:
                    c.Rect(2, 5, 13, 14, TextDim);
                    for (int y = 7; y <= 11; y += 2) for (int x = 4; x <= 11; x += 2) c.Set(x, y, win);
                    c.Rect(6, 12, 9, 14, UIDark);
                    c.Rect(3, 1, 12, 4, Money); for (int x = 4; x <= 10; x += 3) { c.VLine(x + 1, 1, 4, Outline); }
                    break;
                case 2:
                    c.Rect(4, 2, 11, 14, glass);
                    for (int y = 4; y <= 13; y += 2) c.HLine(5, 10, y, UI);
                    c.VLine(5, 2, 14, White);
                    c.Rect(6, 0, 9, 1, Power); c.Set(7, 0, White);
                    c.Rect(2, 11, 13, 14, UIDark); c.Rect(6, 12, 9, 14, Money);
                    break;
                default:
                    c.Rect(1, 4, 7, 14, Hex("3D63A8")); c.Rect(8, 0, 14, 14, Hex("2E4A7A"));
                    for (int y = 6; y <= 13; y += 2) c.HLine(2, 6, y, Power.WithA(1f));
                    for (int y = 2; y <= 13; y += 2) { c.Set(9, y, Power); c.Set(11, y, Power); c.Set(13, y, Power); }
                    c.Rect(9, 0, 13, 0, Money);
                    break;
            }
        }

        static void Lab(PixelCanvas c, int v, int f)
        {
            switch (v)
            {
                case 0:
                    c.Rect(1, 2, 14, 10, White);
                    c.Rect(2, 3, 13, 9, UIDeep);
                    c.HLine(3, 8, 4, Research); c.HLine(3, 6, 6, Research);
                    if (f == 0) c.Set(8, 6, White);
                    c.HLine(3, 10, 8, Research.WithA(1f));
                    c.Rect(7, 11, 8, 12, Metal);
                    c.Rect(4, 13, 11, 14, Metal); c.HLine(4, 11, 13, White);
                    break;
                case 1:
                    c.Rect(2, 6, 13, 14, White);
                    c.Rect(1, 5, 14, 6, Research);
                    c.Rect(7, 7, 8, 9, Cool); c.Rect(5, 10, 10, 13, Cool); c.Rect(6, 11, 9, 13, Research);
                    c.Set(f == 0 ? 7 : 8, f == 0 ? 11 : 12, White);
                    c.Rect(2, 1, 4, 4, Metal);
                    break;
                case 2:
                    c.Rect(2, 9, 13, 14, Metal); c.HLine(2, 13, 9, White);
                    c.Disc(8f, 9f, 5.2f, White, 8);
                    c.Rect(7, 3, 8, 8, UIDeep);
                    c.Rect(5, 11, 6, 12, UIDeep); c.Rect(9, 11, 10, 12, UIDeep);
                    c.Set(12, 10, f == 0 ? Research : Power);
                    break;
                default:
                    c.Rect(2, 2, 13, 14, Hex("2A2F45"));
                    c.HLine(2, 13, 2, Hex("4A5170"));
                    c.Disc(8f, 8f, 3.4f, f == 0 ? Purple : Cool);
                    c.Disc(8f, 8f, 1.6f, White);
                    c.Set(3, 13, Cool); c.Set(5, 13, Purple); c.Set(12, 13, f == 0 ? Power : Cool);
                    break;
            }
        }

        static void Booster(PixelCanvas c, int v, int f)
        {
            Color acc = v == 0 ? Purple : Hex("FF5AE0");
            c.Rect(7, 4, 8, 14, Metal); c.VLine(7, 4, 14, White);
            c.HLine(5, 10, 7, acc); c.HLine(4, 11, 10, acc);
            c.Rect(5, 13, 10, 14, MetalDark);
            c.Disc(8f, 3f, 1.8f, f == 0 ? Power : White);
        }

        // ---------------------------------------------------------------- terrain
        public static void GrassTile(PixelCanvas c, int ox, int oy, int seed)
        {
            c.Rect(ox, oy, ox + 15, oy + 15, Grass);
            var r = new System.Random(seed);
            for (int k = 0; k < 7; k++)
            {
                int x = ox + r.Next(1, 15), y = oy + r.Next(1, 14);
                c.Set(x, y, GrassDark);
                if (r.Next(2) == 0) c.Set(x, y - 1, GrassLight);
            }
        }

        public static void TreeOn(PixelCanvas c, int ox, int oy, int seed)
        {
            var t = new PixelCanvas(16, 16);
            var r = new System.Random(seed);
            void DrawPine(int px, int py, int h)
            {
                for (int i = 0; i < h; i++)
                {
                    int hw = (i + 1) / 2;
                    t.HLine(px - hw, px + hw, py + i, Pine);
                    if (hw > 0) t.Set(px + hw, py + i, PineDark);
                    if (i % 2 == 1) t.Set(px - hw, py + i, GrassDark);
                }
                t.Set(px, py + h, Dirt);
            }
            int o = r.Next(0, 2);
            DrawPine(4 + o, 2, 7);
            DrawPine(11 - o, 4, 7);
            DrawPine(7, 7, 7);
            t.Outline(Hex("1E5E3C"));
            c.Paste(t, ox, oy);
        }

        public static void RockOn(PixelCanvas c, int ox, int oy, int seed)
        {
            var t = new PixelCanvas(16, 16);
            var r = new System.Random(seed);
            int peak = 5 + r.Next(0, 4);
            for (int y = 2; y <= 13; y++)
            {
                int hw = Mathf.Clamp((y - 2) * 7 / 11 + 1, 1, 7);
                t.HLine(peak - hw, peak + hw, y, Rock);
                t.HLine(peak - hw, peak - 1, y, RockLight);
            }
            for (int y = 2; y <= 4; y++) t.HLine(peak - (y - 1), peak + (y - 2), y, White);
            int p2 = peak + 5;
            for (int y = 7; y <= 13; y++)
            {
                int hw = Mathf.Clamp((y - 7) * 4 / 6 + 1, 1, 4);
                t.HLine(p2 - hw, p2 + hw, y, Rock);
                t.Set(p2 - hw, y, RockLight);
            }
            t.Outline(Outline);
            c.Paste(t, ox, oy);
        }

        // whole island baked into one texture; water tiles transparent
        public static Texture2D BakeTerrain(int[] terrain, int w, int h, Texture2D reuse)
        {
            const int T = 16;
            var c = new PixelCanvas(w * T, h * T);
            bool Land(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && terrain[y * w + x] != 0;

            // shallow foam around land
            var foam = SeaLight.WithA(0.55f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (Land(x, y)) continue;
                int ox = x * T, oy = y * T;
                if (Land(x, y - 1)) for (int i = 0; i < T; i++) { c.Blend(ox + i, oy + 6, foam); }
                if (Land(x - 1, y)) for (int i = 0; i < T; i++) { c.Blend(ox, oy + i, foam); c.Blend(ox + 1, oy + i, foam.WithA(0.3f)); }
                if (Land(x + 1, y)) for (int i = 0; i < T; i++) { c.Blend(ox + T - 1, oy + i, foam); c.Blend(ox + T - 2, oy + i, foam.WithA(0.3f)); }
                if (Land(x, y + 1)) for (int i = 0; i < T; i++) { c.Blend(ox + i, oy + T - 1, foam); }
            }

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!Land(x, y)) continue;
                int ox = x * T, oy = y * T, seed = y * 977 + x * 131;
                GrassTile(c, ox, oy, seed);
                if (!Land(x, y - 1)) c.HLine(ox, ox + T - 1, oy, GrassLight);
                if (!Land(x - 1, y)) c.VLine(ox, oy, oy + T - 1, GrassDark);
                if (!Land(x + 1, y)) c.VLine(ox + T - 1, oy, oy + T - 1, GrassDark);
                if (!Land(x, y + 1))
                {
                    c.HLine(ox, ox + T - 1, oy + T - 1, GrassDark);
                    // cliff hanging into the water tile below
                    int cy = oy + T;
                    c.Rect(ox, cy, ox + T - 1, cy + 3, Dirt);
                    for (int i = 0; i < T; i += 3) c.Set(ox + i + (y % 2), cy + 1 + (i % 2), DirtDark);
                    c.HLine(ox, ox + T - 1, cy + 4, DirtDark);
                    for (int i = 0; i < T; i++) c.Blend(ox + i, cy + 5, Outline.WithA(0.25f));
                }
            }
            // obstacles on top so they overlap cleanly
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int v = terrain[y * w + x];
                if (v == (int)Terrain.Tree) TreeOn(c, x * T, y * T, y * 31 + x * 17);
                else if (v == (int)Terrain.Rock) RockOn(c, x * T, y * T, y * 13 + x * 7);
            }
            return c.ToTexture(reuse);
        }

        public static Texture2D WaterTexture()
        {
            var c = new PixelCanvas(64, 64);
            c.Rect(0, 0, 63, 63, Sea);
            void Wave(int x, int y)
            {
                c.HLine(x + 1, x + 3, y, SeaLight);
                c.Set(x, y + 1, SeaLight); c.Set(x + 4, y + 1, SeaLight);
                c.HLine(x + 1, x + 3, y + 2, SeaDark.WithA(1f));
            }
            Wave(6, 8); Wave(40, 22); Wave(18, 44); Wave(50, 56);
            c.Set(28, 16, SeaLight); c.Set(58, 6, SeaLight); c.Set(10, 30, SeaDark); c.Set(44, 40, SeaDark);
            var t = c.ToTexture();
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        // ---------------------------------------------------------------- UI frames
        public static Sprite Frame(string kind)
        {
            string ck = "f:" + kind;
            if (cache.TryGetValue(ck, out var s)) return s;
            var c = new PixelCanvas(12, 12);
            Color fill, hi, lo;
            switch (kind)
            {
                case "button": fill = UI; hi = UILight; lo = UIDark; break;
                case "buttonDown": fill = UIDark; hi = UIDark; lo = UIDeep; break;
                case "buttonHover": fill = UILight; hi = Hex("94BBEE"); lo = UI; break;
                case "buttonGreen": fill = Hex("39B85C"); hi = Hex("5FD67E"); lo = Hex("23803D"); break;
                case "buttonGray": fill = Hex("5A6680"); hi = Hex("737F99"); lo = Hex("3F4860"); break;
                case "buttonRed": fill = Hex("D6455E"); hi = Hex("EE6A80"); lo = Hex("962A3D"); break;
                case "buttonYellow": fill = Hex("F2C230"); hi = Hex("FFE07A"); lo = Hex("B88A12"); break;
                case "window": fill = UIDeep; hi = UI; lo = Hex("172442"); break;
                case "slot": fill = UIDark; hi = Hex("26406E"); lo = Hex("38598F"); break;
                case "dark": fill = Outline.WithA(0.85f); hi = fill; lo = fill; break;
                default: fill = UI; hi = UILight; lo = UIDark; break;
            }
            c.Rect(1, 1, 10, 10, fill);
            c.HLine(1, 10, 1, hi); c.HLine(2, 9, 2, hi);
            c.HLine(1, 10, 10, lo); c.HLine(1, 10, 9, lo);
            c.Outline(K);
            // round corners
            c.Erase(0, 0); c.Erase(11, 0); c.Erase(0, 11); c.Erase(11, 11);
            c.Set(1, 1, K); c.Set(10, 1, K); c.Set(1, 10, K); c.Set(10, 10, K);
            s = c.ToSprite(25, new Vector4(4, 4, 4, 4));
            s.name = ck;
            cache[ck] = s;
            return s;
        }

        public static Sprite Solid()
        {
            if (cache.TryGetValue("solid", out var s)) return s;
            var c = new PixelCanvas(4, 4);
            c.Rect(0, 0, 3, 3, White);
            s = c.ToSprite(25);
            cache["solid"] = s;
            return s;
        }

        public static Sprite Pixel()
        {
            if (cache.TryGetValue("pixel", out var s)) return s;
            var c = new PixelCanvas(1, 1);
            c.Set(0, 0, Color.white);
            s = c.ToSprite(1);
            cache["pixel"] = s;
            return s;
        }

        // selection / hover bracket
        public static Sprite Cursor(Color col)
        {
            string ck = "cur:" + ColorUtility.ToHtmlStringRGBA(col);
            if (cache.TryGetValue(ck, out var s)) return s;
            var c = new PixelCanvas(16, 16);
            for (int i = 0; i < 4; i++)
            {
                c.Set(i, 0, col); c.Set(0, i, col); c.Set(15 - i, 0, col); c.Set(15, i, col);
                c.Set(i, 15, col); c.Set(0, 15 - i, col); c.Set(15 - i, 15, col); c.Set(15, 15 - i, col);
            }
            s = c.ToSprite();
            cache[ck] = s;
            return s;
        }

        // ---------------------------------------------------------------- icons (12x12)
        static readonly Dictionary<string, string[]> iconMaps = new Dictionary<string, string[]>
        {
            ["power"] = new[] {
                "......###...", ".....###....", "....###.....", "...###......", "..########..", ".....+##....",
                "....###.....", "...###......", "..##........", ".##.........", "............", "............" },
            ["research"] = new[] {
                "...######...", "....#++#....", "....#++#....", "....#++#....", "...#++++#...", "..#++++++#..",
                "..#******#..", ".#********#.", ".#********#.", ".##########.", "............", "............" },
            ["money"] = new[] {
                ".....#......", "...#####....", "..##.#.##...", "..##.#......", "...####.....", ".....####...",
                ".....#.##...", "..##.#.##...", "...#####....", ".....#......", "............", "............" },
            ["hammer"] = new[] {
                ".#######....", "#########...", "#########...", ".#######....", "....++......", "....++......",
                "....++......", "....++......", "....++......", "....++......", "....++......", "............" },
            ["up"] = new[] {
                ".....##.....", "....####....", "...######...", "..########..", ".##########.", "....####....",
                "....####....", "....####....", "....####....", "....####....", "............", "............" },
            ["remove"] = new[] {
                ".##......##.", ".###....###.", "..###..###..", "...######...", "....####....", "....####....",
                "...######...", "..###..###..", ".###....###.", ".##......##.", "............", "............" },
            ["help"] = new[] {
                "...######...", "..########..", "..##....##..", "........##..", "......###...", ".....###....",
                ".....##.....", "............", ".....##.....", ".....##.....", "............", "............" },
            ["stats"] = new[] {
                ".........##.", ".........##.", "......##.##.", "......##.##.", "...##.##.##.", "...##.##.##.",
                "##.##.##.##.", "##.##.##.##.", "##.##.##.##.", "############", "............", "............" },
            ["menu"] = new[] {
                "............", ".##########.", ".##########.", "............", ".##########.", ".##########.",
                "............", ".##########.", ".##########.", "............", "............", "............" },
            ["back"] = new[] {
                "......##....", ".....###....", "....###.....", "...###......", "..###.......", "..###.......",
                "...###......", "....###.....", ".....###....", "......##....", "............", "............" },
            ["close"] = new[] {
                "............", ".##......##.", "..##....##..", "...##..##...", "....####....", ".....##.....",
                "....####....", "...##..##...", "..##....##..", ".##......##.", "............", "............" },
            ["lock"] = new[] {
                "....####....", "...#....#...", "...#....#...", "...#....#...", "..########..", "..########..",
                "..###++###..", "..###++###..", "..########..", "..########..", "............", "............" },
            ["check"] = new[] {
                "............", "..........##", ".........##.", "........##..", ".##....##...", "..##..##....",
                "...####.....", "....##......", "............", "............", "............", "............" },
            ["heat"] = new[] {
                ".....#......", ".....##.....", "....###.....", "....####....", "...##+###...", "..##++####..",
                "..#++++###..", "..#+++++##..", "...#++++#...", "....####....", "............", "............" },
            ["cool"] = new[] {
                ".....#......", "..#..#..#...", "...#.#.#....", "....###.....", "###########.", "....###.....",
                "...#.#.#....", "..#..#..#...", ".....#......", "............", "............", "............" },
            ["life"] = new[] {
                "............", "..###.###...", ".#+########.", ".#+########.", ".##########.", "..########..",
                "...######...", "....####....", ".....##.....", "............", "............", "............" },
            ["clock"] = new[] {
                "...######...", "..#++++++#..", ".#+++#+++#..", ".#+++#+++#..", ".#+++###+#..", ".#+++++++#..",
                "..#++++++#..", "...######...", "............", "............", "............", "............" },
            ["auto"] = new[] {
                "....#####...", "...##...##..", "..##......#.", "..#.....###.", "..#......#..", "..#.......#.",
                ".###.....#..", "..#......##.", "...##...##..", "....#####...", "............", "............" },
            ["tree"] = new[] {
                ".....#......", "....###.....", "....###.....", "...#####....", "...#####....", "..#######...",
                "..#######...", ".#########..", ".....+......", ".....+......", "............", "............" },
            ["sound"] = new[] {
                "......#.....", ".....##..#..", "..####...#..", "..####.#..#.", "..####.#..#.", "..####...#..",
                ".....##..#..", "......#.....", "............", "............", "............", "............" },
            ["save"] = new[] {
                ".#########..", ".#++++++##..", ".#++++++###.", ".#########..", ".##########.", ".#........#.",
                ".#........#.", ".#........#.", ".##########.", "............", "............", "............" },
            ["star"] = new[] {
                ".....##.....", ".....##.....", "....####....", "############", ".##########.", "...######...",
                "...######...", "..###..###..", "..##....##..", ".#........#.", "............", "............" },
        };

        public static Sprite Icon(string key)
        {
            string ck = "i:" + key;
            if (cache.TryGetValue(ck, out var s)) return s;
            Color main = White, sec = White, ter = White;
            switch (key)
            {
                case "power": main = Power; sec = White; break;
                case "research": main = White; sec = Cool; ter = Research; break;
                case "money": main = Money; break;
                case "hammer": main = Metal; sec = Brick; break;
                case "up": main = Money; break;
                case "remove": main = Danger; break;
                case "help": main = Power; break;
                case "stats": main = Cool; break;
                case "menu": main = White; break;
                case "back": main = White; break;
                case "close": main = White; break;
                case "lock": main = Metal; sec = Outline; break;
                case "check": main = Money; break;
                case "heat": main = Heat; sec = Power; break;
                case "cool": main = Cool; break;
                case "life": main = Danger; sec = White; break;
                case "clock": main = Outline; sec = White; break;
                case "auto": main = Money; break;
                case "tree": main = Pine; sec = Dirt; break;
                case "sound": main = White; break;
                case "save": main = Research; sec = White; break;
                case "star": main = Power; break;
            }
            var c = new PixelCanvas(14, 14);
            if (iconMaps.TryGetValue(key, out var map))
                c.Map(map, 1, 1, ch => ch == '#' ? main : ch == '+' ? sec : ch == '*' ? ter : (Color?)null);
            else
            {
                // building icon fallback: draw the building sprite small
                return null;
            }
            c.Outline(K);
            s = c.ToSprite(14);
            s.name = ck;
            cache[ck] = s;
            return s;
        }

        // icon by key; falls back to building sprite names (for upgrade/research cards)
        public static Sprite AnyIcon(string key)
        {
            var i = Icon(key);
            if (i != null) return i;
            foreach (var d in Defs.Comps) if (d.Sprite == key || d.Id == key) return ForComp(d);
            return Icon("star");
        }
    }
}

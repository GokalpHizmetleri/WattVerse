using UnityEngine;

namespace WattVerse
{
    // Tiny pixel-art drawing surface. Top-left origin, y grows downward.
    public class PixelCanvas
    {
        public readonly int W, H;
        public readonly Color32[] Px;
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public PixelCanvas(int w, int h) { W = w; H = h; Px = new Color32[w * h]; }

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public Color32 Get(int x, int y) => In(x, y) ? Px[y * W + x] : Clear;
        public void Set(int x, int y, Color c) { if (In(x, y)) Px[y * W + x] = c; }
        public void Erase(int x, int y) { if (In(x, y)) Px[y * W + x] = Clear; }

        public void Blend(int x, int y, Color c)
        {
            if (!In(x, y)) return;
            Color b = Px[y * W + x];
            Color r = Color.Lerp(b, c, c.a); r.a = Mathf.Max(b.a, c.a);
            Px[y * W + x] = r;
        }

        public void Rect(int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Set(x, y, c);
        }

        public void HLine(int x0, int x1, int y, Color c) { for (int x = x0; x <= x1; x++) Set(x, y, c); }
        public void VLine(int x, int y0, int y1, Color c) { for (int y = y0; y <= y1; y++) Set(x, y, c); }

        public void Line(int x0, int y0, int x1, int y1, Color c)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void Disc(float cx, float cy, float r, Color c, int yMax = int.MaxValue)
        {
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (y > yMax) continue;
                float ddx = x + 0.5f - cx, ddy = y + 0.5f - cy;
                if (ddx * ddx + ddy * ddy <= r * r) Set(x, y, c);
            }
        }

        // ascii map: legend maps chars to colors, '.' and ' ' are transparent
        public void Map(string[] rows, int ox, int oy, System.Func<char, Color?> legend)
        {
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char ch = rows[y][x];
                if (ch == '.' || ch == ' ') continue;
                var col = legend(ch);
                if (col.HasValue) Set(ox + x, oy + y, col.Value);
            }
        }

        // 1px outline around every opaque shape
        public void Outline(Color c, bool diagonal = false)
        {
            var copy = (Color32[])Px.Clone();
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (copy[y * W + x].a > 0) continue;
                bool edge = false;
                for (int oy = -1; oy <= 1 && !edge; oy++)
                for (int ox = -1; ox <= 1 && !edge; ox++)
                {
                    if (ox == 0 && oy == 0) continue;
                    if (!diagonal && ox != 0 && oy != 0) continue;
                    int nx = x + ox, ny = y + oy;
                    if (nx >= 0 && ny >= 0 && nx < W && ny < H && copy[ny * W + nx].a > 0) edge = true;
                }
                if (edge) Px[y * W + x] = c;
            }
        }

        public void Paste(PixelCanvas src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++)
            for (int x = 0; x < src.W; x++)
            {
                var c = src.Px[y * src.W + x];
                if (c.a == 0) continue;
                if (c.a == 255) Set(ox + x, oy + y, c); else Blend(ox + x, oy + y, c);
            }
        }

        public Texture2D ToTexture(Texture2D reuse = null)
        {
            var tex = reuse != null && reuse.width == W && reuse.height == H ? reuse : new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var flipped = new Color32[W * H];
            for (int y = 0; y < H; y++) System.Array.Copy(Px, y * W, flipped, (H - 1 - y) * W, W);
            tex.SetPixels32(flipped);
            tex.Apply(false);
            return tex;
        }

        public Sprite ToSprite(float ppu = 16, Vector4 border = default)
        {
            var tex = ToTexture();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }
    }
}

using System;
using System.Text;
using UnityEngine;

namespace WattVerse
{
    [Serializable]
    public class Cell
    {
        public int id = -1;
        public double heat;
        public double life;
        public bool spent;

        public void Clear() { id = -1; heat = 0; life = 0; spent = false; }
    }

    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public int seed;
        public int w;                 // map width the save was made with (0 = old 24x14 landscape)
        public int[] terrain;
        public Cell[] cells;
        public double money = Defs.StartMoney;
        public double power;
        public double rp;
        public double lifeEarned;
        public double rpEarned;
        public int[] upgrades;
        public int[] research;
        public int objective;
        public bool won;
        public long lastSave;
        public float musicVol = 0.5f;
        public float sfxVol = 0.8f;
        public double incomeRate;
        public double rpRate;
        public double totalSold;
        public double totalPower;
        public int explosions;
        public int built;
        public int treesCleared;
        public int rocksCleared;
        public double playTime;
        public bool helpSeen;

        public static SaveData New(int seed)
        {
            var s = new SaveData { seed = seed, w = Defs.W };
            s.terrain = MapGen.Generate(seed);
            s.Normalize();
            return s;
        }

        public void Normalize()
        {
            int n = Defs.W * Defs.H;
            MigrateOrientation();
            if (terrain == null || terrain.Length != n) terrain = MapGen.Generate(seed);
            if (cells == null || cells.Length != n)
            {
                var old = cells;
                cells = new Cell[n];
                for (int i = 0; i < n; i++) cells[i] = old != null && i < old.Length && old[i] != null ? old[i] : new Cell();
            }
            for (int i = 0; i < n; i++)
            {
                if (cells[i] == null) cells[i] = new Cell();
                if (cells[i].id >= Defs.Comps.Count || terrain[i] != (int)Terrain.Grass) cells[i].Clear();
            }
            upgrades = Resize(upgrades, Defs.Upgrades.Count);
            research = Resize(research, Defs.Research.Count);
        }

        // saves from the landscape (24x14) build: transpose so the same island stands upright
        void MigrateOrientation()
        {
            if (w == Defs.W) return;
            int oldW = w == 0 ? Defs.H : w, oldH = Defs.W * Defs.H / Math.Max(1, oldW);
            if (oldW == Defs.H && oldH == Defs.W && terrain != null && terrain.Length == oldW * oldH)
            {
                var t = new int[terrain.Length];
                var c = cells != null && cells.Length == terrain.Length ? new Cell[cells.Length] : null;
                for (int y = 0; y < oldH; y++)
                for (int x = 0; x < oldW; x++)
                {
                    int from = y * oldW + x, to = x * Defs.W + y;   // new (x', y') = (y, x)
                    t[to] = terrain[from];
                    if (c != null) c[to] = cells[from];
                }
                terrain = t;
                if (c != null) cells = c;
            }
            w = Defs.W;
        }

        static int[] Resize(int[] a, int n)
        {
            if (a != null && a.Length == n) return a;
            var r = new int[n];
            if (a != null) Array.Copy(a, r, Math.Min(a.Length, n));
            return r;
        }
    }

    public static class MapGen
    {
        // a few grassy islands with forests and rocky hills, guaranteed clear start pad in the middle
        public static int[] Generate(int seed)
        {
            int w = Defs.W, h = Defs.H;
            var t = new int[w * h];
            var rng = new System.Random(seed);
            float ox = (float)rng.NextDouble() * 1000f, oy = (float)rng.NextDouble() * 1000f;
            float fx = (float)rng.NextDouble() * 1000f, fy = (float)rng.NextDouble() * 1000f;

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)w - 0.5f, ny = y / (float)h - 0.5f;
                float d = Mathf.Sqrt(nx * nx * 1.6f + ny * ny * 1.1f);
                float n = Mathf.PerlinNoise(ox + x * 0.18f, oy + y * 0.18f) * 0.7f + Mathf.PerlinNoise(ox * 2 + x * 0.4f, oy + y * 0.4f) * 0.3f;
                float land = n - d * 0.8f;
                int v = land > 0.02f ? (int)Terrain.Grass : (int)Terrain.Water;
                if (v == (int)Terrain.Grass)
                {
                    float f = Mathf.PerlinNoise(fx + x * 0.3f, fy + y * 0.3f);
                    if (f > 0.74f) v = (int)Terrain.Rock;
                    else if (f > 0.52f || rng.NextDouble() < 0.1) v = (int)Terrain.Tree;
                }
                t[y * w + x] = v;
            }

            // clear start pad (5x3) in the middle, always grass
            int cx = w / 2, cy = h / 2;
            for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 3; x <= cx + 2; x++)
                t[y * w + x] = (int)Terrain.Grass;
            // ring of trees around the pad so clearing is the natural next step
            for (int y = cy - 2; y <= cy + 2; y++)
            for (int x = cx - 4; x <= cx + 3; x++)
            {
                int i = y * w + x;
                bool edge = y == cy - 2 || y == cy + 2 || x == cx - 4 || x == cx + 3;
                if (edge && t[i] == (int)Terrain.Water) t[i] = (int)Terrain.Tree;
            }
            // edge row stays water so the island never touches the frame
            for (int x = 0; x < w; x++) { t[x] = 0; t[(h - 1) * w + x] = 0; }
            for (int y = 0; y < h; y++) { t[y * w] = 0; t[y * w + w - 1] = 0; }
            return t;
        }
    }

    public static class SaveSystem
    {
        const string Key = "wattverse_save_v2";

        public static SaveData Load()
        {
            try
            {
                if (!PlayerPrefs.HasKey(Key)) return null;
                var s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                s?.Normalize();
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("WattVerse: save could not be read, starting fresh. " + e.Message);
                return null;
            }
        }

        public static void Save(SaveData s)
        {
            s.lastSave = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save(); // WebGL: flushes to IndexedDB
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static string Export(SaveData s)
        {
            s.lastSave = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(s)));
        }

        public static SaveData Import(string code)
        {
            try
            {
                var json = Encoding.UTF8.GetString(Convert.FromBase64String(code.Trim()));
                var s = JsonUtility.FromJson<SaveData>(json);
                if (s == null || s.terrain == null) return null;
                s.Normalize();
                return s;
            }
            catch { return null; }
        }
    }
}

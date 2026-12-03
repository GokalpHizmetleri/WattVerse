using System;
using UnityEngine;

namespace WattVerse
{
    // Single owner of game state. UI, audio and FX subscribe to its events.
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public SaveData S;
        public bool Paused;

        // per-second rates from the last tick (for HUD)
        public double PowerPerSec, MoneyPerSec, RpPerSec;
        public double PowerCap { get; private set; }
        public float TickProgress => (float)(tickTimer / TickInterval);
        public double TickInterval => Defs.TickFor(S.upgrades[Defs.U_Clock]);

        public event Action Ticked;
        public event Action<int> CellChanged;      // cell index, -1 = all
        public event Action<int> Exploded;
        public event Action<int, double> Sold;     // cell index (-1 manual), money
        public event Action<int> Objective;        // objective index completed
        public event Action Won;
        public event Action<string, Color> Toast;
        public event Action StateReset;

        double tickTimer, saveTimer;
        double[] heatIn, heatDelta;
        public const int N = Defs.W * Defs.H;
        public double OfflineMoney, OfflineRp, OfflineSeconds;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            heatIn = new double[N];
            heatDelta = new double[N];
            S = SaveSystem.Load() ?? SaveData.New(UnityEngine.Random.Range(1, 999999));
            ApplyOffline();
            RecalcCap();
        }

        void ApplyOffline()
        {
            if (S.lastSave <= 0) return;
            double dt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - S.lastSave;
            if (dt < 60) return;
            dt = Math.Min(dt, 8 * 3600);
            double eff = 0.25 + 0.15 * S.research[Defs.R_Offline];
            OfflineSeconds = dt;
            OfflineMoney = S.incomeRate * dt * eff;
            OfflineRp = S.rpRate * dt * eff;
            S.money += OfflineMoney; S.lifeEarned += OfflineMoney;
            S.rp += OfflineRp; S.rpEarned += OfflineRp;
        }

        void Update()
        {
            if (Paused) return;
            float dt = Time.deltaTime;
            S.playTime += dt;
            tickTimer += dt;
            int guard = 0;
            while (tickTimer >= TickInterval && guard++ < 20)
            {
                tickTimer -= TickInterval;
                Tick();
            }
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer > 10) { saveTimer = 0; Save(); }
        }

        void OnApplicationPause(bool p) { if (p) Save(); }
        void OnApplicationFocus(bool f) { if (!f) Save(); }
        void OnApplicationQuit() { Save(); }

        public void Save() { if (S != null) SaveSystem.Save(S); }

        // ---------------- multipliers ----------------
        int U(int i) => S.upgrades[i];
        int R(int i) => S.research[i];
        public double GenPower(CompDef d) => d.Power * (1 + 0.25 * U(Defs.U_Overclock[d.Tier])) * (1 + 0.10 * R(Defs.R_Power));
        public double LifeMult => (1 + 0.15 * U(Defs.U_Life)) * (1 + 0.20 * R(Defs.R_Fuel));
        public double CoolMult => (1 + 0.20 * U(Defs.U_Cooler)) * (1 + 0.15 * R(Defs.R_Thermo));
        public double PipeMult => (1 + 0.20 * U(Defs.U_Pipe)) * (1 + 0.15 * R(Defs.R_Thermo));
        public double CapMult => (1 + 0.20 * U(Defs.U_Thermal)) * (1 + 0.20 * R(Defs.R_Material));
        public double BatteryMult => 1 + 0.25 * U(Defs.U_Battery);
        public double OfficeMult => 1 + 0.25 * U(Defs.U_Office);
        public double LabMult => 1 + 0.25 * U(Defs.U_Lab);
        public double Price => (1 + 0.10 * U(Defs.U_Price)) * (1 + 0.10 * R(Defs.R_Econ));
        public double BoostMult => 1 + 0.20 * U(Defs.U_Booster);
        public double MaxLife(CompDef d) => d.Life * LifeMult;
        public double HeatCapOf(CompDef d) => (d.Cat == Cat.Generator ? d.SelfCap : d.HeatCap) * CapMult;
        public double TreeCost => Math.Ceiling(20 * Math.Pow(1.12, S.treesCleared) * (1 - 0.1 * R(Defs.R_Land)));
        public double RockCost => Math.Ceiling(400 * Math.Pow(1.2, S.rocksCleared) * (1 - 0.1 * R(Defs.R_Land)));

        public bool Unlocked(CompDef d) => d.StartUnlocked || (d.UnlockResearch >= 0 && S.research[d.UnlockResearch] > 0);
        public bool Unlocked(string id) => Unlocked(Defs.C(id));

        public int Count(string id)
        {
            int idx = Defs.Id(id), c = 0;
            foreach (var cell in S.cells) if (cell.id == idx) c++;
            return c;
        }

        public int CountCat(Cat cat)
        {
            int c = 0;
            foreach (var cell in S.cells) if (cell.id >= 0 && Defs.Comps[cell.id].Cat == cat) c++;
            return c;
        }

        public static int X(int i) => i % Defs.W;
        public static int Y(int i) => i / Defs.W;
        public Terrain TerrainAt(int i) => (Terrain)S.terrain[i];

        static readonly int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
        public int Neighbor(int i, int k)
        {
            int x = X(i) + dx[k], y = Y(i) + dy[k];
            if (x < 0 || y < 0 || x >= Defs.W || y >= Defs.H) return -1;
            return y * Defs.W + x;
        }

        public int WaterNeighbors(int i)
        {
            int w = 0;
            for (int k = 0; k < 4; k++) { int n = Neighbor(i, k); if (n >= 0 && S.terrain[n] == (int)Terrain.Water) w++; }
            return w;
        }

        public double BoostAt(int i)
        {
            double b = 0;
            for (int k = 0; k < 4; k++)
            {
                int n = Neighbor(i, k);
                if (n < 0) continue;
                var c = S.cells[n];
                if (c.id >= 0 && Defs.Comps[c.id].Cat == Cat.Booster) b += Defs.Comps[c.id].AmpBonus * BoostMult;
            }
            return b;
        }

        bool IsHeatNode(int i, out CompDef d)
        {
            d = null;
            var c = S.cells[i];
            if (c.id < 0 || c.spent) return false;
            d = Defs.Comps[c.id];
            return d.HoldsHeat || d.MakesHeat;
        }

        void RecalcCap()
        {
            double cap = Defs.BasePowerCap;
            foreach (var c in S.cells) if (c.id >= 0 && Defs.Comps[c.id].Cat == Cat.Battery) cap += Defs.Comps[c.id].PowerCap * BatteryMult;
            PowerCap = cap;
            if (S.power > cap) S.power = cap;
        }

        // ---------------- simulation ----------------
        public void Tick()
        {
            var cells = S.cells;
            Array.Clear(heatIn, 0, N);
            Array.Clear(heatDelta, 0, N);
            double produced = 0;
            bool autoReplace = R(Defs.R_Auto) > 0;

            // 1. generators
            for (int i = 0; i < N; i++)
            {
                var c = cells[i];
                if (c.id < 0) continue;
                var d = Defs.Comps[c.id];
                if (d.Cat != Cat.Generator || c.spent) continue;
                double amp = BoostAt(i);
                produced += GenPower(d) * (1 + amp);
                if (d.Heat > 0)
                {
                    double h = d.Heat * (1 + amp * 0.5);
                    int holders = 0;
                    for (int k = 0; k < 4; k++) { int n = Neighbor(i, k); if (n >= 0 && cells[n].id >= 0 && Defs.Comps[cells[n].id].HoldsHeat) holders++; }
                    if (holders > 0)
                    {
                        for (int k = 0; k < 4; k++) { int n = Neighbor(i, k); if (n >= 0 && cells[n].id >= 0 && Defs.Comps[cells[n].id].HoldsHeat) heatIn[n] += h / holders; }
                    }
                    else c.heat += h;
                }
                c.life -= 1;
                if (c.life <= 0)
                {
                    if (autoReplace && S.money >= d.Cost) { S.money -= d.Cost; c.life = MaxLife(d); }
                    else { c.spent = true; c.heat = 0; }
                    CellChanged?.Invoke(i);
                }
            }
            for (int i = 0; i < N; i++) if (heatIn[i] > 0) cells[i].heat += heatIn[i];

            // 2. pipes balance heat with every heat node around them
            for (int i = 0; i < N; i++)
            {
                var c = cells[i];
                if (c.id < 0) continue;
                var d = Defs.Comps[c.id];
                if (d.Cat != Cat.Pipe) continue;
                double rate = d.Rate * PipeMult, capA = HeatCapOf(d);
                for (int k = 0; k < 4; k++)
                {
                    int n = Neighbor(i, k);
                    if (n < 0 || !IsHeatNode(n, out var nd)) continue;
                    double capB = HeatCapOf(nd);
                    if (capB <= 0) continue;
                    double ra = (c.heat + heatDelta[i]) / capA, rb = (cells[n].heat + heatDelta[n]) / capB;
                    double move = (ra - rb) * Math.Min(capA, capB) * 0.5;
                    move = Math.Max(-rate, Math.Min(rate, move));
                    heatDelta[i] -= move; heatDelta[n] += move;
                }
            }
            for (int i = 0; i < N; i++) if (heatDelta[i] != 0) cells[i].heat = Math.Max(0, cells[i].heat + heatDelta[i]);

            // 3. cooling + overheating
            for (int i = 0; i < N; i++)
            {
                var c = cells[i];
                if (c.id < 0 || c.spent) continue;
                var d = Defs.Comps[c.id];
                int water = WaterNeighbors(i);
                if (d.Cat == Cat.Cooler) c.heat = Math.Max(0, c.heat - d.Rate * CoolMult * (1 + 0.25 * water));
                else if (d.MakesHeat) c.heat = Math.Max(0, c.heat - d.SelfCap * CapMult * 0.01 * (1 + water));
                if ((d.HoldsHeat || d.MakesHeat) && c.heat > HeatCapOf(d)) Explode(i);
            }

            // 4. power storage, labs, offices
            RecalcCap();
            S.power = Math.Min(PowerCap, S.power + produced);
            S.totalPower += produced;
            double rpGain = 0, moneyGain = 0;
            for (int i = 0; i < N; i++)
            {
                var c = cells[i];
                if (c.id < 0) continue;
                var d = Defs.Comps[c.id];
                if (d.Cat == Cat.Lab && S.power >= d.PowerUse) { S.power -= d.PowerUse; rpGain += d.Rp * LabMult; }
            }
            for (int i = 0; i < N; i++)
            {
                var c = cells[i];
                if (c.id < 0) continue;
                var d = Defs.Comps[c.id];
                if (d.Cat != Cat.Office || S.power <= 0) continue;
                double sell = Math.Min(S.power, d.Sell * OfficeMult);
                if (sell <= 0) continue;
                S.power -= sell;
                double m = sell * Price;
                moneyGain += m;
                S.totalSold += sell;
                Sold?.Invoke(i, m);
            }
            S.rp += rpGain; S.rpEarned += rpGain;
            S.money += moneyGain; S.lifeEarned += moneyGain;

            double t = TickInterval;
            PowerPerSec = produced / t;
            MoneyPerSec = moneyGain / t;
            RpPerSec = rpGain / t;
            S.incomeRate = S.incomeRate * 0.9 + MoneyPerSec * 0.1;
            S.rpRate = S.rpRate * 0.9 + RpPerSec * 0.1;

            EmergencyFund();
            CheckObjectives();
            Ticked?.Invoke();
        }

        void Explode(int i)
        {
            S.cells[i].Clear();
            S.explosions++;
            Exploded?.Invoke(i);
            CellChanged?.Invoke(i);
        }

        void EmergencyFund()
        {
            if (S.money >= 5 || S.power >= 1) return;
            foreach (var c in S.cells) if (c.id >= 0 && Defs.Comps[c.id].Cat == Cat.Generator && !c.spent) return;
            S.money = 5;
            Toast?.Invoke("Acil durum fonu: $5 verildi", Palette.Money);
        }

        public void CheckObjectives()
        {
            while (S.objective < Defs.Objectives.Count && Defs.Objectives[S.objective].Done(this))
            {
                var o = Defs.Objectives[S.objective];
                S.money += o.Reward;
                int idx = S.objective;
                S.objective++;
                Objective?.Invoke(idx);
                if (S.objective == Defs.Objectives.Count && !S.won) { S.won = true; Won?.Invoke(); }
            }
        }

        // ---------------- player actions ----------------
        public enum PlaceResult { Ok, NoMoney, Blocked, Locked }

        public PlaceResult Place(int i, int compIdx)
        {
            var d = Defs.Comps[compIdx];
            var c = S.cells[i];
            if (S.terrain[i] != (int)Terrain.Grass || c.id >= 0) return PlaceResult.Blocked;
            if (!Unlocked(d)) return PlaceResult.Locked;
            if (S.money < d.Cost) return PlaceResult.NoMoney;
            S.money -= d.Cost;
            c.id = compIdx; c.heat = 0; c.spent = false;
            c.life = d.Cat == Cat.Generator ? MaxLife(d) : 0;
            S.built++;
            RecalcCap();
            CellChanged?.Invoke(i);
            CheckObjectives();
            return PlaceResult.Ok;
        }

        public bool Refuel(int i)
        {
            var c = S.cells[i];
            if (c.id < 0 || !c.spent) return false;
            var d = Defs.Comps[c.id];
            if (S.money < d.Cost) return false;
            S.money -= d.Cost;
            c.spent = false; c.life = MaxLife(d); c.heat = 0;
            CellChanged?.Invoke(i);
            return true;
        }

        public double RefundOf(int i)
        {
            var c = S.cells[i];
            if (c.id < 0) return 0;
            var d = Defs.Comps[c.id];
            if (d.Cat == Cat.Generator) return c.spent ? 0 : Math.Floor(d.Cost * 0.5 * (c.life / MaxLife(d)));
            return Math.Floor(d.Cost * 0.5);
        }

        public bool Remove(int i)
        {
            var c = S.cells[i];
            if (c.id < 0) return false;
            double r = RefundOf(i);
            S.money += r;
            c.Clear();
            RecalcCap();
            CellChanged?.Invoke(i);
            return true;
        }

        public double ClearCost(int i) => TerrainAt(i) == Terrain.Tree ? TreeCost : TerrainAt(i) == Terrain.Rock ? RockCost : -1;

        public bool ClearTerrain(int i)
        {
            var t = TerrainAt(i);
            if (t != Terrain.Tree && t != Terrain.Rock) return false;
            double cost = ClearCost(i);
            if (S.money < cost) return false;
            S.money -= cost;
            S.terrain[i] = (int)Terrain.Grass;
            if (t == Terrain.Tree) S.treesCleared++; else S.rocksCleared++;
            CellChanged?.Invoke(i);
            CheckObjectives();
            return true;
        }

        public double SellAll()
        {
            if (S.power <= 0) return 0;
            double m = S.power * Price;
            S.totalSold += S.power;
            S.power = 0;
            S.money += m; S.lifeEarned += m;
            Sold?.Invoke(-1, m);
            CheckObjectives();
            return m;
        }

        public bool BuyUpgrade(int idx)
        {
            var u = Defs.Upgrades[idx];
            int l = S.upgrades[idx];
            if (l >= u.MaxLevel) return false;
            double cost = u.Cost(l);
            if (S.money < cost) return false;
            S.money -= cost;
            S.upgrades[idx]++;
            RecalcCap();
            CheckObjectives();
            return true;
        }

        public bool BuyResearch(int idx)
        {
            var u = Defs.Research[idx];
            int l = S.research[idx];
            if (l >= u.MaxLevel) return false;
            double cost = u.Cost(l);
            if (S.rp < cost) return false;
            S.rp -= cost;
            S.research[idx]++;
            CheckObjectives();
            return true;
        }

        public void HardReset()
        {
            float mv = S.musicVol, sv = S.sfxVol;
            SaveSystem.Delete();
            S = SaveData.New(UnityEngine.Random.Range(1, 999999));
            S.musicVol = mv; S.sfxVol = sv;
            RecalcCap();
            Save();
            StateReset?.Invoke();
        }

        public bool ImportSave(string code)
        {
            var s = SaveSystem.Import(code);
            if (s == null) return false;
            S = s;
            RecalcCap();
            Save();
            StateReset?.Invoke();
            return true;
        }

        public void RaiseToast(string msg, Color c) => Toast?.Invoke(msg, c);
    }
}

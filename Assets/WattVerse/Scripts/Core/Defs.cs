using System;
using System.Collections.Generic;

namespace WattVerse
{
    public enum Cat { Generator, Cooler, Tank, Pipe, Battery, Office, Lab, Booster }
    public enum Terrain { Water = 0, Grass = 1, Tree = 2, Rock = 3 }

    public class CompDef
    {
        public int Index;
        public string Id, Name, Desc;
        public Cat Cat;
        public int Tier;
        public double Cost;
        public double Power, Heat, Life, SelfCap;   // generators
        public double HeatCap, Rate;                // coolers / tanks / pipes
        public double PowerCap;                     // batteries
        public double Sell;                         // offices: power sold per tick
        public double Rp, PowerUse;                 // labs
        public double AmpBonus;                     // boosters
        public string Sprite;                       // sprite key
        public int Variant;                         // palette variant of the sprite
        public bool StartUnlocked;
        public int UnlockResearch = -1;

        public bool HoldsHeat => Cat == Cat.Cooler || Cat == Cat.Tank || Cat == Cat.Pipe;
        public bool MakesHeat => Cat == Cat.Generator && Heat > 0;
    }

    public class UpgradeDef
    {
        public int Index;
        public string Id, Name;
        public Func<int, string> Desc;
        public double BaseCost, CostMult;
        public int MaxLevel;
        public int UnlockComp = -1;   // research: unlocks this component
        public int RequiresComp = -1; // upgrade only visible once this component is unlocked
        public string Icon;
        public double Cost(int level) => Math.Ceiling(BaseCost * Math.Pow(CostMult, level));
    }

    public class ObjectiveDef
    {
        public string Text;
        public Func<GameManager, bool> Done;
        public double Reward;
    }

    public static class Defs
    {
        public const int W = 14, H = 24;   // portrait island (phones held upright)
        public const double BasePowerCap = 20;
        public const double StartMoney = 10;

        public static readonly List<CompDef> Comps = new List<CompDef>();
        public static readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>();
        public static readonly List<UpgradeDef> Research = new List<UpgradeDef>();
        public static readonly List<ObjectiveDef> Objectives = new List<ObjectiveDef>();
        static readonly Dictionary<string, int> byId = new Dictionary<string, int>();

        public static readonly (string name, Cat[] cats)[] Tabs =
        {
            ("ÜRETİM", new[] { Cat.Generator, Cat.Booster }),
            ("SOĞUTMA", new[] { Cat.Cooler, Cat.Tank, Cat.Pipe }),
            ("DEPO", new[] { Cat.Battery }),
            ("TİCARET", new[] { Cat.Office, Cat.Lab }),
        };

        public static readonly int[] U_Overclock = new int[6];
        public static int U_Life, U_Office, U_Battery, U_Lab, U_Cooler, U_Thermal, U_Pipe, U_Clock, U_Price, U_Booster;
        public static int R_Power, R_Thermo, R_Econ, R_Material, R_Fuel, R_Auto, R_Land, R_Offline;
        public static int GenCount = 6;

        public static int Id(string id) => byId[id];
        public static CompDef C(string id) => Comps[byId[id]];

        static Defs()
        {
            // ---------- generators ----------
            Gen("wind", "Rüzgar Gülü", 5, 1, 0, 50, 0, "Rüzgardan temiz enerji. Isı üretmez ama ömrü kısadır.", true);
            Gen("solar", "Güneş Paneli", 80, 6, 0, 80, 0, "Güneşi güce çevirir. Isı üretmez.");
            Gen("furnace", "Biyokütle Fırını", 1500, 45, 30, 100, 400, "Çok güç verir ama ısınır. Yanına soğutucu koy!");
            Gen("geo", "Jeotermal Kule", 30000, 350, 300, 120, 4000, "Yerin derinliklerinden güç. Ciddi soğutma ister.");
            Gen("fusion", "Füzyon Reaktörü", 800000, 3500, 4000, 150, 50000, "Şişede bir yıldız. Soğutma şart.");
            Gen("zero", "Sıfır-Nokta Kristali", 3e7, 40000, 60000, 200, 800000, "Boşluğun enerjisini söker. Adanın efsanesi.");

            // ---------- boosters ----------
            Add(new CompDef { Id = "boost1", Name = "Rezonans Anteni", Cat = Cat.Booster, Cost = 2500, AmpBonus = 0.20, Sprite = "booster", Variant = 0,
                Desc = "Komşu jeneratörlerin gücünü %20 artırır (ısılarını %10)." });
            Add(new CompDef { Id = "boost2", Name = "Kuantum Prizma", Cat = Cat.Booster, Tier = 1, Cost = 1e6, AmpBonus = 0.50, Sprite = "booster", Variant = 1,
                Desc = "Komşu jeneratörlerin gücünü %50 artırır (ısılarını %25)." });

            // ---------- coolers ----------
            Cooler("fan", "Soğutma Fanı", 300, 100, 12, 0);
            Cooler("tower", "Soğutma Kulesi", 6000, 1500, 150, 1);
            Cooler("cryo", "Kriyo Kule", 150000, 20000, 1800, 2);
            Cooler("void", "Boşluk Menfezi", 4e6, 300000, 25000, 3);

            // ---------- tanks ----------
            Tank("tank1", "Su Tankı", 200, 600, 0);
            Tank("tank2", "Kriyo Tankı", 8000, 8000, 1);
            Tank("tank3", "Nitro Tankı", 300000, 120000, 2);

            // ---------- pipes ----------
            Pipe("pipe1", "Isı Borusu", 500, 200, 20, 0);
            Pipe("pipe2", "Gelişmiş Boru", 15000, 2500, 250, 1);
            Pipe("pipe3", "Kuantum Boru", 500000, 30000, 3000, 2);

            // ---------- batteries ----------
            Battery("bat1", "Batarya", 15, 50, 0, true);
            Battery("bat2", "Büyük Batarya", 400, 800, 1);
            Battery("bat3", "Lityum Depo", 12000, 15000, 2);
            Battery("bat4", "Plazma Hücresi", 400000, 300000, 3);
            Battery("bat5", "Singülarite Deposu", 1.5e7, 8e6, 4);

            // ---------- offices ----------
            Office("off1", "Satış Ofisi", 50, 2, 0, true);
            Office("off2", "Enerji Borsası", 2000, 40, 1);
            Office("off3", "Ticaret Kulesi", 60000, 800, 2);
            Office("off4", "Mega Holding", 2e6, 15000, 3);

            // ---------- labs ----------
            Lab("lab1", "Bilgisayar", 100, 0.2, 1, 0, true);
            Lab("lab2", "Laboratuvar", 5000, 3, 12, 1);
            Lab("lab3", "Araştırma Merkezi", 200000, 40, 150, 2);
            Lab("lab4", "Kuantum Bilgisayar", 8e6, 600, 2000, 3);

            // ---------- research: unlocks (append only!) ----------
            Unlock("solar", 10); Unlock("bat2", 25); Unlock("off2", 60); Unlock("fan", 30); Unlock("furnace", 60);
            Unlock("tank1", 60); Unlock("lab2", 100); Unlock("pipe1", 150); Unlock("tower", 400); Unlock("bat3", 600);
            Unlock("geo", 800); Unlock("boost1", 900); Unlock("off3", 1500); Unlock("tank2", 1200); Unlock("pipe2", 2500);
            Unlock("lab3", 3000); Unlock("cryo", 8000); Unlock("bat4", 12000); Unlock("fusion", 15000); Unlock("tank3", 20000);
            Unlock("off4", 30000); Unlock("pipe3", 40000); Unlock("lab4", 60000); Unlock("boost2", 80000); Unlock("void", 150000);
            Unlock("bat5", 250000); Unlock("zero", 400000);

            // ---------- research: levels ----------
            R_Power = Res("r_power", "Güç Bilimi", 20, 1.8, 30, "power", l => $"Tüm güç üretimi +%10 / seviye (şu an +%{l * 10})");
            R_Thermo = Res("r_thermo", "Termodinamik", 30, 1.8, 30, "cool", l => $"Soğutucu ve boru hızı +%15 / seviye (şu an +%{l * 15})");
            R_Econ = Res("r_econ", "Ekonomi", 25, 1.8, 30, "money", l => $"Güç satış fiyatı +%10 / seviye (şu an +%{l * 10})");
            R_Material = Res("r_mat", "Malzeme Bilimi", 30, 1.8, 30, "heat", l => $"Tüm ısı kapasiteleri +%20 / seviye (şu an +%{l * 20})");
            R_Fuel = Res("r_fuel", "Yakıt Kimyası", 20, 1.8, 20, "life", l => $"Jeneratör ömrü +%20 / seviye (şu an +%{l * 20})");
            R_Auto = Res("r_auto", "Otomasyon", 150, 1, 1, "auto", l => "Ömrü biten jeneratörler parası yettikçe otomatik yenilenir");
            R_Land = Res("r_land", "Arazi Mühendisliği", 50, 2, 8, "tree", l => $"Ağaç ve kaya temizleme maliyeti -%10 / seviye (şu an -%{l * 10})");
            R_Offline = Res("r_off", "Uzaktan Yönetim", 80, 2, 5, "clock", l => $"Çevrimdışı kazanç %{25 + l * 15}");

            // ---------- money upgrades (append only!) ----------
            for (int t = 0; t < GenCount; t++)
            {
                var g = Comps[t];
                U_Overclock[t] = Up(new UpgradeDef { Id = "oc_" + g.Id, Name = g.Name + " Verimi", RequiresComp = t, Icon = g.Sprite,
                    BaseCost = Math.Max(20, g.Cost * 6), CostMult = 1.9, MaxLevel = 30, Desc = l => $"{g.Name} gücü +%25 / seviye (şu an +%{l * 25})" });
            }
            U_Life = Up(new UpgradeDef { Id = "life", Name = "Dayanıklı Parçalar", Icon = "life", BaseCost = 60, CostMult = 2.2, MaxLevel = 25, Desc = l => $"Jeneratör ömrü +%15 / seviye (şu an +%{l * 15})" });
            U_Office = Up(new UpgradeDef { Id = "office", Name = "Satış Ekibi", Icon = "off1", RequiresComp = Id("off1"), BaseCost = 120, CostMult = 2.1, MaxLevel = 30, Desc = l => $"Ofislerin satış hızı +%25 / seviye (şu an +%{l * 25})" });
            U_Battery = Up(new UpgradeDef { Id = "battery", Name = "Hücre Yoğunluğu", Icon = "bat1", BaseCost = 40, CostMult = 2.0, MaxLevel = 30, Desc = l => $"Batarya kapasitesi +%25 / seviye (şu an +%{l * 25})" });
            U_Lab = Up(new UpgradeDef { Id = "lab", Name = "Hızlı İşlemciler", Icon = "lab1", BaseCost = 250, CostMult = 2.2, MaxLevel = 30, Desc = l => $"Araştırma üretimi +%25 / seviye (şu an +%{l * 25})" });
            U_Cooler = Up(new UpgradeDef { Id = "cooler", Name = "Güçlü Fanlar", Icon = "fan", RequiresComp = Id("fan"), BaseCost = 800, CostMult = 2.2, MaxLevel = 30, Desc = l => $"Soğutucu hızı +%20 / seviye (şu an +%{l * 20})" });
            U_Thermal = Up(new UpgradeDef { Id = "thermal", Name = "Isıl Yalıtım", Icon = "tank1", RequiresComp = Id("furnace"), BaseCost = 1000, CostMult = 2.2, MaxLevel = 30, Desc = l => $"Isı kapasiteleri +%20 / seviye (şu an +%{l * 20})" });
            U_Pipe = Up(new UpgradeDef { Id = "pipe", Name = "Geniş Borular", Icon = "pipe1", RequiresComp = Id("pipe1"), BaseCost = 1500, CostMult = 2.2, MaxLevel = 30, Desc = l => $"Boru transfer hızı +%20 / seviye (şu an +%{l * 20})" });
            U_Clock = Up(new UpgradeDef { Id = "clock", Name = "Saat Hızı", Icon = "clock", BaseCost = 500, CostMult = 3.2, MaxLevel = 12, Desc = l => $"Tüm ada daha hızlı çalışır (tik: {TickFor(l):0.00}sn)" });
            U_Price = Up(new UpgradeDef { Id = "price", Name = "Pazarlama", Icon = "money", BaseCost = 300, CostMult = 2.4, MaxLevel = 30, Desc = l => $"Güç satış fiyatı +%10 / seviye (şu an +%{l * 10})" });
            U_Booster = Up(new UpgradeDef { Id = "booster", Name = "Rezonans Ayarı", Icon = "booster", RequiresComp = Id("boost1"), BaseCost = 20000, CostMult = 2.5, MaxLevel = 20, Desc = l => $"Anten ve prizma etkisi +%20 / seviye (şu an +%{l * 20})" });

            // ---------- objectives ----------
            Obj("Bir Rüzgar Gülü kur", g => g.Count("wind") > 0, 5);
            Obj("Bir Batarya kur", g => g.Count("bat1") > 0, 10);
            Obj("Sarı SAT butonuyla güç sat", g => g.S.totalSold > 0, 10);
            Obj("Bir Satış Ofisi kur", g => g.CountCat(Cat.Office) > 0, 25);
            Obj("Bir Bilgisayar kur", g => g.CountCat(Cat.Lab) > 0, 40);
            Obj("Güneş Paneli'ni araştır", g => g.Unlocked("solar"), 50);
            Obj("Bir ağaç temizle", g => g.S.treesCleared > 0, 60);
            Obj("Toplam $1K kazan", g => g.S.lifeEarned >= 1000, 150);
            Obj("Bir Biyokütle Fırını kur", g => g.Count("furnace") > 0, 400);
            Obj("Fırının yanına Soğutma Fanı koy", g => g.Count("fan") > 0 && g.Count("furnace") > 0, 500);
            Obj("Saniyede 100 güç üret", g => g.PowerPerSec >= 100, 2000);
            Obj("Bir Jeotermal Kule kur", g => g.Count("geo") > 0, 15000);
            Obj("Toplam $1M kazan", g => g.S.lifeEarned >= 1e6, 100000);
            Obj("Bir Füzyon Reaktörü kur", g => g.Count("fusion") > 0, 400000);
            Obj("Saniyede 50K güç üret", g => g.PowerPerSec >= 5e4, 2e6);
            Obj("Sıfır-Nokta Kristali'ni çalıştır", g => g.Count("zero") > 0, 2e7);
        }

        public static double TickFor(int clockLevel) => Math.Pow(0.9, clockLevel);

        static int Add(CompDef d) { d.Index = Comps.Count; Comps.Add(d); byId[d.Id] = d.Index; return d.Index; }
        static int Up(UpgradeDef d) { d.Index = Upgrades.Count; Upgrades.Add(d); return d.Index; }
        static void Obj(string text, Func<GameManager, bool> done, double reward) => Objectives.Add(new ObjectiveDef { Text = text, Done = done, Reward = reward });

        static void Unlock(string id, double rp)
        {
            var c = C(id);
            var r = new UpgradeDef { Id = "u_" + id, Name = c.Name, UnlockComp = c.Index, BaseCost = rp, CostMult = 1, MaxLevel = 1, Icon = c.Sprite,
                Desc = l => (c.Cat == Cat.Generator ? "Yeni jeneratör: " : "Yeni bina: ") + c.Desc };
            r.Index = Research.Count; Research.Add(r);
            c.UnlockResearch = r.Index;
        }

        static int Res(string id, string name, double cost, double mult, int max, string icon, Func<int, string> desc)
        {
            var r = new UpgradeDef { Id = id, Name = name, BaseCost = cost, CostMult = mult, MaxLevel = max, Icon = icon, Desc = desc };
            r.Index = Research.Count; Research.Add(r);
            return r.Index;
        }

        static void Gen(string id, string name, double cost, double p, double h, double life, double selfCap, string desc, bool start = false)
        {
            int tier = 0; foreach (var c in Comps) if (c.Cat == Cat.Generator) tier++;
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Generator, Tier = tier, Cost = cost, Power = p, Heat = h, Life = life, SelfCap = selfCap,
                Sprite = id, Desc = desc, StartUnlocked = start });
        }

        static void Cooler(string id, string name, double cost, double cap, double rate, int tier) =>
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Cooler, Tier = tier, Cost = cost, HeatCap = cap, Rate = rate, Sprite = tier == 0 ? "fan" : "tower", Variant = tier,
                Desc = $"Komşu jeneratörlerin ısısını emer, her tikte {Num.Fmt(rate)} ısı atar. Suya komşuysa daha hızlı. Kapasite {Num.Fmt(cap)}." });

        static void Tank(string id, string name, double cost, double cap, int tier) =>
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Tank, Tier = tier, Cost = cost, HeatCap = cap, Sprite = "tank", Variant = tier,
                Desc = $"Isıyı atmaz ama {Num.Fmt(cap)} ısı depolar. Boruyla soğutuculara aktar." });

        static void Pipe(string id, string name, double cost, double cap, double rate, int tier) =>
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Pipe, Tier = tier, Cost = cost, HeatCap = cap, Rate = rate, Sprite = "pipe", Variant = tier,
                Desc = $"Komşularıyla ısıyı dengeler (tik başına {Num.Fmt(rate)}). Kapasite {Num.Fmt(cap)}." });

        static void Battery(string id, string name, double cost, double cap, int tier, bool start = false) =>
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Battery, Tier = tier, Cost = cost, PowerCap = cap, Sprite = "battery", Variant = tier, StartUnlocked = start,
                Desc = $"Güç depolama kapasitesini +{Num.Fmt(cap)} artırır." });

        static void Office(string id, string name, double cost, double sell, int tier, bool start = false) =>
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Office, Tier = tier, Cost = cost, Sell = sell, Sprite = "office", Variant = tier, StartUnlocked = start,
                Desc = $"Her tikte depodan {Num.Fmt(sell)} gücü otomatik satar." });

        static void Lab(string id, string name, double cost, double rp, double use, int tier, bool start = false) =>
            Add(new CompDef { Id = id, Name = name, Cat = Cat.Lab, Tier = tier, Cost = cost, Rp = rp, PowerUse = use, Sprite = "lab", Variant = tier, StartUnlocked = start,
                Desc = $"Her tikte {Num.Fmt(use)} güç harcayıp {Num.Fmt(rp)} araştırma puanı üretir." });
    }
}

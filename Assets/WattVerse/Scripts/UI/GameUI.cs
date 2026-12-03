using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WattVerse
{
    public class GameUI : MonoBehaviour
    {
        public static GameUI I { get; private set; }
        GameManager G => GameManager.I;

        RectTransform canvasRt, hudLayer, windowLayer, overlayLayer;
        RectTransform topBar, sellRt, toolbarRt;
        GridLayoutGroup toolbarGrid, tabsGrid;
        RectTransform listHolder;
        CanvasScaler scaler;
        public MapView Map;
        Fx fx;

        // hud
        TextMeshProUGUI powerVal, powerRate, rpVal, rpRate, moneyVal, moneyRate;
        Image powerBarFill;
        PixelButton sellBtn;
        TextMeshProUGUI sellLabel;
        readonly Dictionary<string, PixelButton> toolBtns = new Dictionary<string, PixelButton>();

        // build panel
        RectTransform buildPanel, buildList;
        bool buildOpen = true;
        int tab;
        readonly List<PixelButton> tabBtns = new List<PixelButton>();
        readonly List<(PixelButton btn, CompDef d, TextMeshProUGUI cost)> buildItems = new List<(PixelButton, CompDef, TextMeshProUGUI)>();

        // info / objective / toast
        RectTransform infoPanel;
        TextMeshProUGUI infoText;
        Image infoIcon;
        CompDef hoverItem;
        RectTransform objPanel;
        TextMeshProUGUI objText, objCount;
        RectTransform toastRt;
        TextMeshProUGUI toastText;
        readonly Queue<(string, Color)> toasts = new Queue<(string, Color)>();
        bool toastBusy;

        // windows
        RectTransform windowRoot;
        Image dim;
        Action windowRefresh;
        string openWindow;
        float refreshTimer;

        // title
        RectTransform title;
        bool started;
        Image fade;
        Vector2 lastCanvasSize;

        static string H(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public void Build(Canvas canvas)
        {
            I = this;
            canvasRt = (RectTransform)canvas.transform;
            scaler = canvas.GetComponent<CanvasScaler>();

            var mapRt = UIKit.Rect("MapView", canvasRt); mapRt.Fill();
            Map = mapRt.gameObject.AddComponent<MapView>();
            Map.Build(canvasRt);
            Map.HoverChanged += _ => RefreshInfo();

            var fxRt = UIKit.Rect("FX", canvasRt); fxRt.Fill();
            hudLayer = UIKit.Rect("HUD", canvasRt); hudLayer.Fill();
            windowLayer = UIKit.Rect("Windows", canvasRt); windowLayer.Fill();
            overlayLayer = UIKit.Rect("Overlay", canvasRt); overlayLayer.Fill();

            var flash = UIKit.Img("Flash", overlayLayer, SpriteLib.Solid(), Color.clear);
            flash.rectTransform.Fill(); flash.enabled = false;
            fx = gameObject.AddComponent<Fx>();
            fx.Init(fxRt, flash);
            fx.ShakeTarget = mapRt;

            BuildHud();
            BuildToolbar();
            BuildBuildPanel();
            BuildInfo();
            BuildObjective();
            BuildToast();
            BuildTitle();

            fade = UIKit.Img("Fade", overlayLayer, SpriteLib.Solid(), Palette.Outline.WithA(0));
            fade.rectTransform.Fill(); fade.raycastTarget = false;

            G.Ticked += OnTick;
            G.Exploded += OnExploded;
            G.Sold += OnSold;
            G.Objective += OnObjective;
            G.Won += OnWon;
            G.Toast += (m, c) => Toast(m, c);
            G.StateReset += () => { RebuildBuildList(); RefreshObjective(); CloseWindow(); };

            SelectTab(0);
            SelectComp(Defs.Comps[0]);
            RefreshObjective();
            hudLayer.gameObject.SetActive(false);
        }

        // ================================================================ layout
        void Update()
        {
            var size = canvasRt.rect.size;
            if (size != lastCanvasSize) { lastCanvasSize = size; Relayout(); }
            UpdateHud();
            HandleKeys();
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0)
            {
                refreshTimer = 0.25f;
                RefreshBuildCosts();
                windowRefresh?.Invoke();
                if (infoPanel.gameObject.activeSelf) RefreshInfo();
            }
            if (!started && title != null)
            {
                var prompt = title.Find("Prompt")?.GetComponent<TextMeshProUGUI>();
                if (prompt) prompt.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.9f);
                var logo = title.Find("Logo");
                if (logo) logo.localPosition = new Vector3(0, logo.localPosition.y + Mathf.Sin(Time.unscaledTime * 2f) * 0.15f, 0);
                if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) StartGame();
            }
        }

        public bool Portrait { get; private set; }

        void Relayout()
        {
            var size = canvasRt.rect.size;
            bool portrait = Screen.width < Screen.height * 0.95f;
            var wantRef = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            if (scaler.referenceResolution != wantRef) { scaler.referenceResolution = wantRef; lastCanvasSize = Vector2.zero; return; }
            Portrait = portrait;
            float left, right = 16, top, bottom, fitBottom;
            if (!portrait)
            {
                topBar.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1)).Pos(0, -10, 1020, 100);
                sellRt.Anchor(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1)).Pos(-14, -12, 200, 96);
                toolbarRt.Anchor(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1)).Pos(10, -120, 100, 7 * 86 + 12);
                toolbarGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                buildPanel.anchorMin = new Vector2(0, 0); buildPanel.anchorMax = new Vector2(0, 1); buildPanel.pivot = new Vector2(0, 1);
                buildPanel.offsetMin = new Vector2(118, 14); buildPanel.offsetMax = new Vector2(118 + 340, -120);
                tabsGrid.constraintCount = 2;
                tabsGrid.cellSize = new Vector2(154, 44);
                listHolder.offsetMax = new Vector2(-6, -160);
                infoPanel.Anchor(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0)).anchoredPosition = new Vector2(-14, 90);
                objPanel.Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0)).Pos(150, 12, 760, 62);
                left = started ? (buildOpen ? 470 : 120) : 20;
                top = started ? 120 : 20; bottom = started ? 84 : 20;
                fitBottom = bottom;
            }
            else
            {
                topBar.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1));
                topBar.offsetMin = new Vector2(10, -110); topBar.offsetMax = new Vector2(-10, -10);
                sellRt.Anchor(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1)).Pos(-10, -120, 200, 90);
                toolbarRt.Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0)).Pos(0, 10, 7 * 86 + 12, 100);
                toolbarGrid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                float bh = 440;
                buildPanel.anchorMin = new Vector2(0, 0); buildPanel.anchorMax = new Vector2(1, 0); buildPanel.pivot = new Vector2(0.5f, 0);
                buildPanel.offsetMin = new Vector2(10, 120); buildPanel.offsetMax = new Vector2(-10, 120 + bh);
                tabsGrid.constraintCount = 4;
                tabsGrid.cellSize = new Vector2(244, 52);
                listHolder.offsetMax = new Vector2(-6, -110);
                float infoY = buildOpen ? 120 + bh + 10 : 120;
                infoPanel.Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0)).anchoredPosition = new Vector2(0, infoY);
                objPanel.Anchor(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1)).Pos(10, -120, size.x - 240, 90);
                left = 10; right = 10;
                top = started ? 220 : 20;
                fitBottom = started ? 120 : 20;
                bottom = started && buildOpen ? 120 + bh + 10 : fitBottom;
            }
            var area = new Rect(left - size.x / 2, bottom - size.y / 2, size.x - left - right, size.y - top - bottom);
            // portrait: tiles keep their size when the build sheet opens; the map scrolls above it instead
            var fit = portrait ? new Rect(left - size.x / 2, fitBottom - size.y / 2, size.x - left - right, size.y - top - fitBottom) : area;
            Map.Layout(area, fit);
            fx.PixelSize = Mathf.Max(2f, Mathf.Round(Map.Cell / 16f));
            if (title != null)
            {
                float k = Mathf.Min(1f, size.x / 1500f);
                foreach (var n in new[] { "Logo", "Sub" }) { var t = title.Find(n); if (t) t.localScale = Vector3.one * k; }
            }
        }

        // ================================================================ HUD
        void BuildHud()
        {
            var bar = UIKit.Rect("TopBar", hudLayer);
            topBar = bar;
            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 14; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;

            Resource(bar, "power", Palette.Power, out powerVal, out powerRate, true);
            Resource(bar, "research", Palette.Research, out rpVal, out rpRate, false);
            Resource(bar, "money", Palette.Money, out moneyVal, out moneyRate, false);

            sellBtn = UIKit.Button("Sell", hudLayer, "buttonYellow", DoSell);
            sellRt = (RectTransform)sellBtn.transform;
            var i1 = UIKit.Icon(sellBtn.Content, SpriteLib.Icon("power"), 52); i1.rectTransform.anchoredPosition = new Vector2(-58, 10);
            var arrow = UIKit.Text("Arrow", sellBtn.Content, ">", 40, Palette.Outline, TextAlignmentOptions.Center); arrow.rectTransform.anchoredPosition = new Vector2(0, 14); arrow.rectTransform.sizeDelta = new Vector2(60, 50);
            var i2 = UIKit.Icon(sellBtn.Content, SpriteLib.Icon("money"), 52); i2.rectTransform.anchoredPosition = new Vector2(58, 10);
            sellLabel = UIKit.Text("Val", sellBtn.Content, "", 22, Palette.Outline, TextAlignmentOptions.Center);
            sellLabel.rectTransform.anchoredPosition = new Vector2(0, -28); sellLabel.rectTransform.sizeDelta = new Vector2(190, 30);
            sellLabel.fontStyle = FontStyles.Bold;
        }

        void Resource(RectTransform parent, string icon, Color col, out TextMeshProUGUI val, out TextMeshProUGUI rate, bool bar)
        {
            var p = UIKit.Panel(icon + "Res", parent, "window", false);
            var ic = UIKit.Icon(p.transform, SpriteLib.Icon(icon), 60);
            ic.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f)).Pos(14, 2, 60, 60);
            val = UIKit.Text("Val", p.transform, "0", 36, col);
            val.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1));
            val.rectTransform.offsetMin = new Vector2(84, -56); val.rectTransform.offsetMax = new Vector2(-10, -8);
            rate = UIKit.Text("Rate", p.transform, "", 24, Palette.TextDim);
            rate.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0));
            rate.rectTransform.offsetMin = new Vector2(86, 12); rate.rectTransform.offsetMax = new Vector2(-10, 44);
            if (bar)
            {
                var bg = UIKit.Img("BarBg", p.transform, SpriteLib.Solid(), Palette.Outline);
                bg.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0));
                bg.rectTransform.offsetMin = new Vector2(84, 8); bg.rectTransform.offsetMax = new Vector2(-14, 14);
                powerBarFill = UIKit.Img("Fill", bg.transform, SpriteLib.Solid(), Palette.Power);
                powerBarFill.rectTransform.anchorMin = Vector2.zero; powerBarFill.rectTransform.anchorMax = new Vector2(0, 1);
                powerBarFill.rectTransform.offsetMin = new Vector2(1, 1); powerBarFill.rectTransform.offsetMax = new Vector2(-1, -1);
                rate.rectTransform.offsetMin = new Vector2(86, 16); rate.rectTransform.offsetMax = new Vector2(-10, 46);
            }
        }

        double shownMoney, shownRp, shownPower;

        void UpdateHud()
        {
            var s = G.S;
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f);
            shownMoney = Approach(shownMoney, s.money, k);
            shownRp = Approach(shownRp, s.rp, k);
            shownPower = Approach(shownPower, s.power, k);
            powerVal.text = $"{Num.Fmt(shownPower)}<size=26><color={H(Palette.TextDim)}>/{Num.Fmt(G.PowerCap)}</color></size>";
            powerRate.text = $"+{Num.Fmt(G.PowerPerSec)}/sn";
            rpVal.text = Num.Fmt(shownRp);
            rpRate.text = $"+{Num.Fmt(G.RpPerSec, 2)}/sn";
            moneyVal.text = Num.Money(shownMoney);
            moneyRate.text = $"+{Num.Money(G.MoneyPerSec)}/sn";
            if (powerBarFill) powerBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)(shownPower / Math.Max(1, G.PowerCap))), 1);
            sellLabel.text = s.power >= 1 ? "+" + Num.Money(s.power * G.Price) : "SAT";
        }

        static double Approach(double cur, double target, float k)
        {
            if (Math.Abs(target - cur) < 0.01 || Math.Abs(target - cur) > Math.Abs(target) * 10 + 1e6) return target;
            return cur + (target - cur) * k;
        }

        void DoSell()
        {
            double m = G.SellAll();
            if (m > 0)
            {
                SynthAudio.I.Play("sell");
                fx.Float(sellBtn.transform.position + new Vector3(0, -60, 0), "+" + Num.Money(m), Palette.Money, 34);
                for (int i = 0; i < 8; i++) fx.Coin(sellBtn.transform.position);
            }
        }

        // ================================================================ toolbar
        void BuildToolbar()
        {
            var tb = UIKit.Panel("Toolbar", hudLayer, "window");
            toolbarRt = tb.rectTransform;
            toolbarGrid = tb.gameObject.AddComponent<GridLayoutGroup>();
            toolbarGrid.cellSize = new Vector2(80, 80); toolbarGrid.spacing = new Vector2(6, 6);
            toolbarGrid.padding = new RectOffset(10, 10, 10, 10);
            toolbarGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; toolbarGrid.constraintCount = 1;
            toolbarGrid.childAlignment = TextAnchor.MiddleCenter;
            Tool("hammer", "İnşa (B)", () => { buildOpen = !buildOpen || Map.Tool != WattVerse.Tool.Build; if (buildOpen) SetTool(WattVerse.Tool.Build); ApplyBuildOpen(); });
            Tool("up", "Yükseltmeler (U)", () => ToggleWindow("up"));
            Tool("research", "Araştırma (R)", () => ToggleWindow("research"));
            Tool("remove", "Kaldır (X)", () => SetTool(Map.Tool == WattVerse.Tool.Remove ? WattVerse.Tool.Inspect : WattVerse.Tool.Remove));
            Tool("help", "Nasıl Oynanır (H)", () => ToggleWindow("help"));
            Tool("stats", "İstatistikler", () => ToggleWindow("stats"));
            Tool("menu", "Menü (Esc)", () => ToggleWindow("menu"));

            void Tool(string icon, string tip, Action a)
            {
                var b = UIKit.Button(icon, tb.transform, "button", a);
                var ic = UIKit.Icon(b.Content, SpriteLib.Icon(icon), 48);
                b.OnHover = () => ShowTip(tip);
                b.OnUnhover = HideTip;
                toolBtns[icon] = b;
            }
        }

        public void SetTool(Tool t)
        {
            Map.Tool = t;
            toolBtns["remove"].Selected = t == WattVerse.Tool.Remove;
            toolBtns["remove"].Refresh();
            toolBtns["hammer"].Selected = t == WattVerse.Tool.Build && buildOpen;
            toolBtns["hammer"].Refresh();
            foreach (var it in buildItems) { it.btn.Selected = t == WattVerse.Tool.Build && Map.BuildComp == it.d.Index; it.btn.Refresh(); }
        }

        void ApplyBuildOpen()
        {
            buildPanel.gameObject.SetActive(buildOpen);
            if (!buildOpen && Map.Tool == WattVerse.Tool.Build) SetTool(WattVerse.Tool.Inspect);
            SetTool(Map.Tool);
            Relayout();
        }

        // ================================================================ build panel
        void BuildBuildPanel()
        {
            var p = UIKit.Panel("BuildPanel", hudLayer, "window");
            buildPanel = p.rectTransform;
            buildPanel.anchorMin = new Vector2(0, 0); buildPanel.anchorMax = new Vector2(0, 1); buildPanel.pivot = new Vector2(0, 1);
            buildPanel.offsetMin = new Vector2(118, 14); buildPanel.offsetMax = new Vector2(118 + 340, -120);

            var head = UIKit.Text("Title", buildPanel, "İNŞA ET", 22, Palette.Power, TextAlignmentOptions.Center, true);
            head.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1)).Pos(0, -14, 0, 30);

            var tabs = UIKit.Rect("Tabs", buildPanel);
            tabs.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1));
            tabs.offsetMin = new Vector2(12, -150); tabs.offsetMax = new Vector2(-12, -52);
            var g = tabsGrid = tabs.gameObject.AddComponent<GridLayoutGroup>();
            g.spacing = new Vector2(8, 8); g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 2;
            g.cellSize = new Vector2(154, 44); g.childAlignment = TextAnchor.UpperCenter;
            for (int i = 0; i < Defs.Tabs.Length; i++)
            {
                int idx = i;
                var b = UIKit.TextButton("Tab" + i, tabs, Defs.Tabs[i].name, "button", () => SelectTab(idx), 22);
                tabBtns.Add(b);
            }

            listHolder = UIKit.Rect("ListHolder", buildPanel);
            listHolder.Fill(10, 12, 6, 160);
            buildList = UIKit.ScrollList(listHolder, out _);
        }

        void SelectTab(int i)
        {
            tab = i;
            for (int k = 0; k < tabBtns.Count; k++) { tabBtns[k].Selected = k == i; tabBtns[k].Refresh(); }
            RebuildBuildList();
        }

        void RebuildBuildList()
        {
            UIKit.Clear(buildList);
            buildItems.Clear();
            foreach (var cat in Defs.Tabs[tab].cats)
            foreach (var d in Defs.Comps)
            {
                if (d.Cat != cat) continue;
                var comp = d;
                var b = UIKit.Button(d.Id, buildList, "button", () => SelectComp(comp));
                UIKit.LE(b.gameObject, 78);
                var icon = UIKit.Icon(b.Content, SpriteLib.ForComp(d), 56);
                icon.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f)).Pos(10, 2, 56, 56);
                var name = UIKit.Text("Name", b.Content, d.Name, 22, Palette.Text);
                name.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)); name.rectTransform.offsetMin = new Vector2(76, -40); name.rectTransform.offsetMax = new Vector2(-6, -8);
                var cost = UIKit.Text("Cost", b.Content, "", 22, Palette.Money);
                cost.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0)); cost.rectTransform.offsetMin = new Vector2(76, 8); cost.rectTransform.offsetMax = new Vector2(-6, 38);
                b.OnHover = () => { hoverItem = comp; RefreshInfo(); };
                b.OnUnhover = () => { if (hoverItem == comp) hoverItem = null; RefreshInfo(); };
                buildItems.Add((b, d, cost));
            }
            RefreshBuildCosts();
            SetTool(Map.Tool);
        }

        void RefreshBuildCosts()
        {
            foreach (var (btn, d, cost) in buildItems)
            {
                bool unlocked = G.Unlocked(d);
                var icon = btn.Content.Find("Icon").GetComponent<Image>();
                var name = btn.Content.Find("Name").GetComponent<TextMeshProUGUI>();
                if (!unlocked)
                {
                    icon.sprite = SpriteLib.Icon("lock");
                    name.text = "???";
                    cost.text = $"<color={H(Palette.Research)}>Araştırma gerekli</color>";
                    btn.Interactable = true;
                }
                else
                {
                    icon.sprite = SpriteLib.ForComp(d);
                    name.text = d.Name;
                    cost.text = $"<color={H(G.S.money >= d.Cost ? Palette.Money : Palette.Heat)}>{Num.Money(d.Cost)}</color>  <size=18>{StatLine(d)}</size>";
                }
            }
        }

        // short headline stat shown under each build item
        static string StatLine(CompDef d)
        {
            string c(Color col) => H(col);
            switch (d.Cat)
            {
                case Cat.Generator: return $"<color={c(Palette.Power)}>+{Num.Fmt(d.Power)} güç</color>" + (d.Heat > 0 ? $" <color={c(Palette.Heat)}>ısınır</color>" : "");
                case Cat.Cooler: return $"<color={c(Palette.Cool)}>-{Num.Fmt(d.Rate)} ısı</color>";
                case Cat.Tank: return $"<color={c(Palette.Cool)}>{Num.Fmt(d.HeatCap)} ısı depo</color>";
                case Cat.Pipe: return $"<color={c(Palette.Warm)}>{Num.Fmt(d.Rate)} ısı akış</color>";
                case Cat.Battery: return $"<color={c(Palette.Power)}>+{Num.Fmt(d.PowerCap)} depo</color>";
                case Cat.Office: return $"<color={c(Palette.Money)}>{Num.Fmt(d.Sell)} güç sat</color>";
                case Cat.Lab: return $"<color={c(Palette.Research)}>+{Num.Fmt(d.Rp, 1)} AP</color>";
                case Cat.Booster: return $"<color={c(Palette.Purple)}>+%{Mathf.RoundToInt((float)d.AmpBonus * 100)} komşu</color>";
            }
            return "";
        }

        void SelectComp(CompDef d)
        {
            if (!G.Unlocked(d))
            {
                SynthAudio.I.Play("error");
                Toast($"{(d.UnlockResearch >= 0 ? "Araştırma menüsünden aç" : "Kilitli")}", Palette.Research);
                return;
            }
            Map.BuildComp = d.Index;
            SetTool(WattVerse.Tool.Build);
        }

        // ================================================================ info / tooltip
        void BuildInfo()
        {
            var p = UIKit.Panel("Info", hudLayer, "window", false);
            infoPanel = p.rectTransform;
            infoPanel.Anchor(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0)).Pos(-14, 90, 480, 200);
            infoIcon = UIKit.Icon(infoPanel, null, 64);
            infoIcon.rectTransform.Anchor(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1)).Pos(14, -14, 64, 64);
            infoText = UIKit.Text("Text", infoPanel, "", 22, Palette.Text);
            infoText.textWrappingMode = TextWrappingModes.Normal;
            infoText.rectTransform.Fill(90, 14, 14, 14);
            infoText.alignment = TextAlignmentOptions.TopLeft;
            infoPanel.gameObject.SetActive(false);
        }

        void ShowTip(string text)
        {
            infoIcon.enabled = false;
            infoText.rectTransform.offsetMin = new Vector2(16, 14);
            infoText.text = text;
            SizeInfo();
            infoPanel.gameObject.SetActive(true);
        }

        void HideTip() { RefreshInfo(); }

        void SizeInfo()
        {
            infoText.ForceMeshUpdate();
            float h = Mathf.Max(infoIcon.enabled ? 92 : 50, infoText.preferredHeight + 30);
            infoPanel.sizeDelta = new Vector2(480, h);
        }

        void RefreshInfo()
        {
            if (!started) { infoPanel.gameObject.SetActive(false); return; }
            string text = null; Sprite icon = null;
            if (hoverItem != null)
            {
                if (G.Unlocked(hoverItem)) { text = CompInfo(hoverItem); icon = SpriteLib.ForComp(hoverItem); }
                else { text = $"<color={H(Palette.Research)}>Kilitli</color>\nAraştırma menüsünden ( <color={H(Palette.Research)}>R</color> ) keşfet."; icon = SpriteLib.Icon("lock"); }
            }
            else if (Map.Hover >= 0) text = CellInfo(Map.Hover, out icon);
            if (text == null) { infoPanel.gameObject.SetActive(false); return; }
            infoIcon.enabled = icon != null;
            infoIcon.sprite = icon;
            infoText.rectTransform.offsetMin = new Vector2(icon != null ? 92 : 16, 14);
            infoText.text = text;
            SizeInfo();
            infoPanel.gameObject.SetActive(true);
        }

        string PerSec(double perTick) => Num.Fmt(perTick / G.TickInterval, 2);

        string CompInfo(CompDef d, int cell = -1)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"<color={H(Palette.Power)}><b>{d.Name}</b></color>\n");
            sb.Append($"<color={H(Palette.TextDim)}>{d.Desc}</color>\n");
            switch (d.Cat)
            {
                case Cat.Generator:
                    double boost = cell >= 0 ? G.BoostAt(cell) : 0;
                    sb.Append($"<color={H(Palette.Power)}>Güç: {PerSec(G.GenPower(d) * (1 + boost))}/sn</color>");
                    if (boost > 0) sb.Append($" <color={H(Palette.Purple)}>(+%{boost * 100:0})</color>");
                    if (d.Heat > 0) sb.Append($"   <color={H(Palette.Heat)}>Isı: {PerSec(d.Heat * (1 + boost * 0.5))}/sn</color>");
                    sb.Append($"\n<color={H(Palette.Text)}>Ömür: {Num.Time(G.MaxLife(d) * G.TickInterval)}</color>");
                    if (d.SelfCap > 0) sb.Append($"   Isı limiti: {Num.Fmt(G.HeatCapOf(d))}");
                    break;
                case Cat.Cooler:
                    sb.Append($"<color={H(Palette.Cool)}>Soğutma: {PerSec(d.Rate * G.CoolMult)}/sn</color>   Kapasite: {Num.Fmt(G.HeatCapOf(d))}");
                    break;
                case Cat.Tank: sb.Append($"<color={H(Palette.Cool)}>Kapasite: {Num.Fmt(G.HeatCapOf(d))}</color>"); break;
                case Cat.Pipe: sb.Append($"<color={H(Palette.Cool)}>Transfer: {PerSec(d.Rate * G.PipeMult)}/sn</color>   Kapasite: {Num.Fmt(G.HeatCapOf(d))}"); break;
                case Cat.Battery: sb.Append($"<color={H(Palette.Power)}>Depolama: +{Num.Fmt(d.PowerCap * G.BatteryMult)}</color>"); break;
                case Cat.Office: sb.Append($"<color={H(Palette.Money)}>Satış: {PerSec(d.Sell * G.OfficeMult)} güç/sn = {Num.Money(d.Sell * G.OfficeMult * G.Price / G.TickInterval)}/sn</color>"); break;
                case Cat.Lab: sb.Append($"<color={H(Palette.Research)}>Araştırma: {PerSec(d.Rp * G.LabMult)}/sn</color>   <color={H(Palette.Power)}>Tüketim: {PerSec(d.PowerUse)} güç/sn</color>"); break;
                case Cat.Booster: sb.Append($"<color={H(Palette.Purple)}>Komşu jeneratörlere +%{d.AmpBonus * G.BoostMult * 100:0} güç</color>"); break;
            }
            if (cell < 0) sb.Append($"\n<color={H(G.S.money >= d.Cost ? Palette.Money : Palette.Heat)}>Fiyat: {Num.Money(d.Cost)}</color>");
            return sb.ToString();
        }

        string CellInfo(int i, out Sprite icon)
        {
            icon = null;
            var terr = G.TerrainAt(i);
            var c = G.S.cells[i];
            switch (terr)
            {
                case Terrain.Water:
                    icon = SpriteLib.Icon("cool");
                    return $"<color={H(Palette.Cool)}><b>Deniz</b></color>\nİnşa edilemez. Suya komşu soğutucular ve ısınan jeneratörler daha hızlı soğur.";
                case Terrain.Tree:
                    icon = SpriteLib.Icon("tree");
                    return $"<color={H(Palette.GrassLight)}><b>Orman</b></color>\nTıkla ve temizle: <color={H(G.S.money >= G.TreeCost ? Palette.Money : Palette.Heat)}>{Num.Money(G.TreeCost)}</color>";
                case Terrain.Rock:
                    icon = SpriteLib.Icon("star");
                    return $"<color={H(Palette.RockLight)}><b>Kaya</b></color>\nTıkla ve patlat: <color={H(G.S.money >= G.RockCost ? Palette.Money : Palette.Heat)}>{Num.Money(G.RockCost)}</color>";
            }
            if (c.id < 0)
            {
                if (Map.Tool == WattVerse.Tool.Build) { var d = Defs.Comps[Map.BuildComp]; icon = SpriteLib.ForComp(d); return CompInfo(d) + "\n<color=#C3D3EE>Tıkla ve inşa et (sürükleyerek çoklu)</color>"; }
                return $"<color={H(Palette.GrassLight)}><b>Boş arazi</b></color>\nSoldan bir bina seç ve buraya yerleştir.";
            }
            var cd = Defs.Comps[c.id];
            icon = SpriteLib.ForComp(cd);
            var s = CompInfo(cd, i);
            if (cd.Cat == Cat.Generator && !c.spent) s += $"\nKalan ömür: {Num.Time(c.life * G.TickInterval)}";
            if ((cd.HoldsHeat || cd.MakesHeat) && !c.spent) s += $"\n<color={H(Palette.Heat)}>Isı: {Num.Fmt(c.heat)} / {Num.Fmt(G.HeatCapOf(cd))}</color>";
            if (c.spent) s += $"\n<color={H(Palette.Warm)}>Tükendi! Tıkla ve {Num.Money(cd.Cost)} ile yenile.</color>";
            int water = G.WaterNeighbors(i);
            if (water > 0 && (cd.Cat == Cat.Cooler || cd.MakesHeat)) s += $"\n<color={H(Palette.Cool)}>Su bonusu: {water} komşu</color>";
            s += $"\n<color={H(Palette.TextDim)}>Sağ tık / X: kaldır (+{Num.Money(G.RefundOf(i))})</color>";
            return s;
        }

        // ================================================================ objective + toast
        void BuildObjective()
        {
            var p = UIKit.Panel("Objective", hudLayer, "window", false);
            objPanel = p.rectTransform;
            objPanel.Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0)).Pos(150, 12, 760, 62);
            var ic = UIKit.Icon(objPanel, SpriteLib.Icon("star"), 40);
            ic.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f)).Pos(14, 0, 40, 40);
            objText = UIKit.Text("Text", objPanel, "", 24, Palette.Text);
            objText.rectTransform.Fill(64, 6, 90, 6);
            objText.alignment = TextAlignmentOptions.MidlineLeft;
            objCount = UIKit.Text("Count", objPanel, "", 20, Palette.TextDim, TextAlignmentOptions.MidlineRight);
            objCount.rectTransform.Fill(0, 6, 16, 6);
        }

        void RefreshObjective()
        {
            var s = G.S;
            if (s.objective < Defs.Objectives.Count)
            {
                var o = Defs.Objectives[s.objective];
                objText.text = $"<color={H(Palette.Power)}>GÖREV:</color> {o.Text}" + (o.Reward > 0 ? $"  <color={H(Palette.Money)}>(+{Num.Money(o.Reward)})</color>" : "");
            }
            else objText.text = $"<color={H(Palette.Power)}>TEBRİKLER!</color> Tüm görevler tamam. Rekorları zorla!";
            objCount.text = $"{Mathf.Min(s.objective, Defs.Objectives.Count)}/{Defs.Objectives.Count}";
        }

        void BuildToast()
        {
            var p = UIKit.Panel("Toast", overlayLayer, "window", false);
            toastRt = p.rectTransform;
            toastRt.Anchor(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1)).Pos(0, 80, 700, 64);
            toastText = UIKit.Text("Text", toastRt, "", 26, Palette.Text, TextAlignmentOptions.Center);
            toastText.rectTransform.Fill(12, 4, 12, 4);
            toastRt.gameObject.SetActive(false);
        }

        public void Toast(string msg, Color c)
        {
            toasts.Enqueue((msg, c));
            if (!toastBusy) StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastBusy = true;
            while (toasts.Count > 0)
            {
                var (m, c) = toasts.Dequeue();
                toastText.text = m; toastText.color = c;
                toastText.ForceMeshUpdate();
                toastRt.sizeDelta = new Vector2(Mathf.Max(400, toastText.preferredWidth + 60), 64);
                toastRt.gameObject.SetActive(true);
                yield return Ease.Tween(0.3f, k => toastRt.anchoredPosition = new Vector2(0, Mathf.Lerp(80, -120, k)), Ease.OutBack);
                yield return new WaitForSecondsRealtime(2.2f);
                yield return Ease.Tween(0.25f, k => toastRt.anchoredPosition = new Vector2(0, Mathf.Lerp(-120, 80, k)), Ease.OutCubic);
                toastRt.gameObject.SetActive(false);
            }
            toastBusy = false;
        }

        // ================================================================ game events
        float lastCoinFx;
        void OnTick() { }

        void OnSold(int cell, double money)
        {
            if (cell < 0) return;
            if (Time.unscaledTime - lastCoinFx < 0.12f) return;
            lastCoinFx = Time.unscaledTime;
            fx.Coin(Map.CellWorld(cell));
            SynthAudio.I.Play("coin", 0.08f, 0.35f, 0.25f);
        }

        void OnExploded(int cell)
        {
            fx.Explosion(Map.CellWorld(cell));
            SynthAudio.I.Play("explode", 0.1f);
            Toast("Bir bina aşırı ısındı ve patladı! Daha fazla soğutma ekle.", Palette.Heat);
        }

        void OnObjective(int idx)
        {
            var o = Defs.Objectives[idx];
            SynthAudio.I.Play("sting", 0f);
            fx.Flash(Palette.Power, 0.3f);
            Toast(o.Reward > 0 ? $"Görev tamam! +{Num.Money(o.Reward)}" : "Görev tamam!", Palette.Power);
            RefreshObjective();
            fx.Pop(objPanel, 0.12f);
        }

        void OnWon() { StartCoroutine(WinRoutine()); }

        IEnumerator WinRoutine()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            SynthAudio.I.Play("win", 0f);
            fx.Flash(Palette.Power, 0.6f);
            fx.Confetti(80);
            OpenWindow("win");
        }

        // ================================================================ windows
        void ToggleWindow(string id)
        {
            if (openWindow == id) CloseWindow(); else OpenWindow(id);
        }

        public void CloseWindow()
        {
            if (windowRoot != null) Destroy(windowRoot.gameObject);
            if (dim != null) Destroy(dim.gameObject);
            windowRoot = null; dim = null; windowRefresh = null; openWindow = null;
        }

        RectTransform Window(string titleText, float w, float h, string iconKey)
        {
            CloseWindow();
            dim = UIKit.Img("Dim", windowLayer, SpriteLib.Solid(), Palette.Outline.WithA(0.55f), true);
            dim.rectTransform.Fill();
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(CloseWindow);

            var p = UIKit.Panel("Window", windowLayer, "window");
            windowRoot = p.rectTransform;
            windowRoot.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f)).Pos(0, -20, w, h);
            var ic = UIKit.Icon(windowRoot, SpriteLib.AnyIcon(iconKey), 48);
            ic.rectTransform.Anchor(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1)).Pos(18, -14, 48, 48);
            var t = UIKit.Text("Title", windowRoot, titleText, 26, Palette.Power, TextAlignmentOptions.Left, true);
            t.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)); t.rectTransform.offsetMin = new Vector2(78, -60); t.rectTransform.offsetMax = new Vector2(-80, -20);
            var close = UIKit.Button("Close", windowRoot, "buttonRed", CloseWindow);
            ((RectTransform)close.transform).Anchor(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1)).Pos(-14, -14, 52, 52);
            UIKit.Icon(close.Content, SpriteLib.Icon("close"), 36);
            StartCoroutine(Ease.Tween(0.22f, k => { if (windowRoot) windowRoot.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k); }, Ease.OutBack));
            var body = UIKit.Rect("Body", windowRoot);
            body.Fill(18, 18, 14, 76);
            return body;
        }

        public void OpenWindow(string id)
        {
            RectTransform body;
            switch (id)
            {
                case "up": body = Window("YÜKSELTMELER", 1000, 780, "up"); BuildUpgrades(body); break;
                case "research": body = Window("ARAŞTIRMA", 1000, 780, "research"); BuildResearch(body); break;
                case "stats": body = Window("İSTATİSTİK", 760, 660, "stats"); BuildStats(body); break;
                case "help": body = Window("NASIL OYNANIR", 960, 760, "help"); BuildHelp(body); break;
                case "menu": body = Window("MENÜ", 760, 760, "menu"); BuildMenu(body); break;
                case "win": body = Window("ZAFER!", 860, 520, "star"); BuildWin(body); break;
                case "offline": body = Window("TEKRAR HOŞ GELDİN", 760, 420, "clock"); BuildOffline(body); break;
                default: return;
            }
            openWindow = id;
        }

        // card used by upgrades and research
        (PixelButton buy, TextMeshProUGUI level, TextMeshProUGUI desc, TextMeshProUGUI cost) Card(RectTransform list, UpgradeDef u, Action onBuy)
        {
            var card = UIKit.Panel(u.Id, list, "slot", false);
            UIKit.LE(card.gameObject, 104);
            var ic = UIKit.Icon(card.transform, SpriteLib.AnyIcon(u.Icon), 64);
            ic.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f)).Pos(16, 0, 64, 64);
            var name = UIKit.Text("Name", card.transform, u.Name, 26, Palette.Text);
            name.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)); name.rectTransform.offsetMin = new Vector2(96, -46); name.rectTransform.offsetMax = new Vector2(-260, -10);
            var level = UIKit.Text("Level", card.transform, "", 22, Palette.Power, TextAlignmentOptions.Right);
            level.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)); level.rectTransform.offsetMin = new Vector2(96, -46); level.rectTransform.offsetMax = new Vector2(-260, -10);
            var desc = UIKit.Text("Desc", card.transform, "", 20, Palette.TextDim);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0)); desc.rectTransform.offsetMin = new Vector2(96, 8); desc.rectTransform.offsetMax = new Vector2(-260, -48);
            var buy = UIKit.Button("Buy", card.transform, "buttonGreen", onBuy);
            ((RectTransform)buy.transform).Anchor(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f)).Pos(-14, 0, 230, 72);
            var cost = UIKit.Text("Cost", buy.Content, "", 24, Palette.Text, TextAlignmentOptions.Center);
            cost.rectTransform.Fill(8, 4, 8, 4);
            return (buy, level, desc, cost);
        }

        void BuildUpgrades(RectTransform body)
        {
            var list = UIKit.ScrollList(body, out _);
            var rows = new List<Action>();
            foreach (var u in Defs.Upgrades)
            {
                var up = u;
                var card = Card(list, u, () =>
                {
                    if (G.BuyUpgrade(up.Index)) { SynthAudio.I.Play("upgrade"); fx.Flash(Palette.Money, 0.15f); }
                    else SynthAudio.I.Play("error");
                    windowRefresh?.Invoke();
                });
                var go = card.buy.transform.parent.gameObject;
                rows.Add(() =>
                {
                    bool visible = up.RequiresComp < 0 || G.Unlocked(Defs.Comps[up.RequiresComp]);
                    go.SetActive(visible);
                    if (!visible) return;
                    int l = G.S.upgrades[up.Index];
                    bool max = l >= up.MaxLevel;
                    double c = up.Cost(l);
                    card.level.text = up.MaxLevel > 1 ? $"Sv {l}/{up.MaxLevel}" : (l > 0 ? "AKTİF" : "");
                    card.desc.text = up.Desc(l);
                    card.cost.text = max ? "MAKS" : Num.Money(c);
                    card.buy.Interactable = !max && G.S.money >= c;
                    card.buy.Refresh();
                });
            }
            windowRefresh = () => { foreach (var r in rows) r(); };
            windowRefresh();
        }

        void BuildResearch(RectTransform body)
        {
            var header = UIKit.Text("RP", body, "", 26, Palette.Research);
            header.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)).Pos(6, 0, 0, 36);
            header.rectTransform.offsetMin = new Vector2(6, -36); header.rectTransform.offsetMax = new Vector2(0, 0);
            var holder = UIKit.Rect("Holder", body); holder.Fill(0, 0, 0, 44);
            var list = UIKit.ScrollList(holder, out _);
            var rows = new List<Action>();

            void Section(string text)
            {
                var t = UIKit.Text("Sec", list, text, 20, Palette.Power, TextAlignmentOptions.Left, true);
                UIKit.LE(t.gameObject, 40);
            }

            void Add(UpgradeDef u)
            {
                var r = u;
                var card = Card(list, u, () =>
                {
                    if (G.BuyResearch(r.Index))
                    {
                        SynthAudio.I.Play("research");
                        fx.Flash(Palette.Research, 0.2f);
                        if (r.UnlockComp >= 0) { Toast($"Yeni: {Defs.Comps[r.UnlockComp].Name}!", Palette.Research); RebuildBuildList(); }
                    }
                    else SynthAudio.I.Play("error");
                    windowRefresh?.Invoke();
                });
                var go = card.buy.transform.parent.gameObject;
                rows.Add(() =>
                {
                    int l = G.S.research[r.Index];
                    bool max = l >= r.MaxLevel;
                    double c = r.Cost(l);
                    if (r.UnlockComp >= 0)
                    {
                        // only the next few undiscovered, in order (discovered ones live in the build list)
                        int pos = r.Index, firstOpen = -1;
                        for (int k = 0; k < Defs.Research.Count; k++) if (Defs.Research[k].UnlockComp >= 0 && G.S.research[k] == 0) { firstOpen = k; break; }
                        go.SetActive(!max && firstOpen >= 0 && pos <= firstOpen + 4);
                        card.level.text = max ? "KEŞFEDİLDİ" : "";
                    }
                    else card.level.text = r.MaxLevel > 1 ? $"Sv {l}/{r.MaxLevel}" : (l > 0 ? "AKTİF" : "");
                    card.desc.text = r.Desc(l);
                    card.cost.text = max ? (r.UnlockComp >= 0 ? "TAMAM" : "MAKS") : $"{Num.Fmt(c)} AP";
                    card.buy.Interactable = !max && G.S.rp >= c;
                    card.buy.Refresh();
                });
            }

            Section("KEŞİFLER");
            foreach (var u in Defs.Research) if (u.UnlockComp >= 0) Add(u);
            Section("BİLİM");
            foreach (var u in Defs.Research) if (u.UnlockComp < 0) Add(u);

            windowRefresh = () =>
            {
                header.text = $"Araştırma Puanı (AP): <b>{Num.Fmt(G.S.rp)}</b>   <color={H(Palette.TextDim)}>+{Num.Fmt(G.RpPerSec, 2)}/sn — Bilgisayar ve laboratuvarlar AP üretir</color>";
                foreach (var r in rows) r();
            };
            windowRefresh();
        }

        void BuildStats(RectTransform body)
        {
            var t = UIKit.Text("Stats", body, "", 26, Palette.Text);
            t.rectTransform.Fill(10, 10, 10, 10);
            t.alignment = TextAlignmentOptions.TopLeft;
            t.lineSpacing = 18;
            windowRefresh = () =>
            {
                var s = G.S;
                int buildings = 0; foreach (var c in s.cells) if (c.id >= 0) buildings++;
                t.text =
                    $"Toplam kazanç: <color={H(Palette.Money)}>{Num.Money(s.lifeEarned)}</color>\n" +
                    $"Satılan güç: <color={H(Palette.Power)}>{Num.Fmt(s.totalSold)}</color>\n" +
                    $"Üretilen güç: <color={H(Palette.Power)}>{Num.Fmt(s.totalPower)}</color>\n" +
                    $"Toplam AP: <color={H(Palette.Research)}>{Num.Fmt(s.rpEarned)}</color>\n" +
                    $"Binalar: {buildings}   (toplam kurulan: {s.built})\n" +
                    $"Temizlenen ağaç / kaya: {s.treesCleared} / {s.rocksCleared}\n" +
                    $"Patlamalar: <color={H(Palette.Heat)}>{s.explosions}</color>\n" +
                    $"Tik süresi: {G.TickInterval:0.00} sn\n" +
                    $"Görevler: {Mathf.Min(s.objective, Defs.Objectives.Count)}/{Defs.Objectives.Count}\n" +
                    $"Oynama süresi: {Num.Time(s.playTime)}\n" +
                    $"Ada tohumu: #{s.seed}";
            };
            windowRefresh();
        }

        void BuildHelp(RectTransform body)
        {
            var list = UIKit.ScrollList(body, out _);
            void P(string head, string text)
            {
                var h = UIKit.Text("H", list, head, 20, Palette.Power, TextAlignmentOptions.Left, true);
                UIKit.LE(h.gameObject, 34);
                var t = UIKit.Text("T", list, text, 24, Palette.Text);
                t.textWrappingMode = TextWrappingModes.Normal;
            }
            P("AMAÇ", "Adanı bir enerji imparatorluğuna çevir! Güç üret, sat, araştır ve en sonunda efsanevi Sıfır-Nokta Kristali'ni çalıştır.");
            P("GÜÇ", "Jeneratörler (Rüzgar Gülü, Güneş Paneli...) her tikte güç üretir. Güç bataryalarda depolanır; depo doluysa fazlası boşa gider. Jeneratörlerin ömrü vardır: sarı çubuk biterse tükenirler. Tükenen jeneratöre tıklayıp yenileyebilirsin.");
            P("PARA", "Gücü sağ üstteki sarı SAT butonuyla elle sat ya da Satış Ofisleri kur; ofisler her tikte gücü otomatik satar.");
            P("ARAŞTIRMA", "Bilgisayar ve laboratuvarlar biraz güç harcayıp Araştırma Puanı (AP) üretir. AP ile yeni binalar keşfeder ve kalıcı bilim seviyeleri alırsın.");
            P("ISI", "Fırın, jeotermal ve füzyon gibi güçlü jeneratörler ısınır. Isı komşu soğutucu, tank ve borulara akar; hiç komşu yoksa jeneratörün kendisinde birikir. Isı limiti aşılırsa bina PATLAR! Soğutucular ısıyı atar, tanklar depolar, borular dengeler. Suya komşu binalar daha hızlı soğur.");
            P("ARAZİ", "Ağaçları ve kayaları tıklayarak temizle, yeni inşa alanı aç. Her temizlik bir öncekinden biraz pahalıdır.");
            P("KONTROLLER", "Sol tık: inşa et / temizle / yenile (basılı tutup sürükleyerek çoklu).  Sağ tık: kaldır (yarı fiyat iade).\nB: inşa  U: yükseltme  R: araştırma  X: kaldırma  H: yardım  Boşluk: gücü sat  Esc: menü / iptal");
            P("KAYIT", "Oyun her 10 saniyede bir tarayıcına otomatik kaydedilir. Kapalıyken de ofislerin kazanç sağlamaya devam eder (çevrimdışı kazanç). Menüden kaydını dışa aktarıp başka cihaza taşıyabilirsin.");
        }

        void BuildMenu(RectTransform body)
        {
            var col = UIKit.Rect("Col", body); col.Fill(30, 10, 30, 10);
            UIKit.VLayout(col.gameObject, 14);

            Slider("Müzik", G.S.musicVol, v => { G.S.musicVol = v; SynthAudio.I.SetVolumes(G.S.musicVol, G.S.sfxVol); });
            Slider("Efektler", G.S.sfxVol, v => { G.S.sfxVol = v; SynthAudio.I.SetVolumes(G.S.musicVol, G.S.sfxVol); });

            var row = UIKit.Rect("Row", col); UIKit.LE(row.gameObject, 70);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 12; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
            UIKit.TextButton("Save", row, "Şimdi Kaydet", "buttonGreen", () => { G.Save(); Toast("Oyun kaydedildi", Palette.Money); });
            UIKit.TextButton("Continue", row, "Devam Et", "button", CloseWindow);

            var lbl = UIKit.Text("ExpLbl", col, "Kayıt kodu (kopyala / yapıştır):", 22, Palette.TextDim);
            UIKit.LE(lbl.gameObject, 28);
            var input = MakeInput(col, "Kaydını taşımak için Dışa Aktar'a bas...");
            UIKit.LE(input.gameObject, 64);

            var row2 = UIKit.Rect("Row2", col); UIKit.LE(row2.gameObject, 64);
            var h2 = row2.gameObject.AddComponent<HorizontalLayoutGroup>(); h2.spacing = 12; h2.childControlWidth = true; h2.childControlHeight = true; h2.childForceExpandWidth = true;
            UIKit.TextButton("Export", row2, "Dışa Aktar", "button", () => { input.text = SaveSystem.Export(G.S); input.Select(); input.selectionAnchorPosition = 0; input.selectionFocusPosition = input.text.Length; Toast("Kod hazır: Ctrl+C ile kopyala", Palette.Research); });
            UIKit.TextButton("Import", row2, "İçe Aktar", "button", () =>
            {
                if (G.ImportSave(input.text)) { Toast("Kayıt yüklendi!", Palette.Money); SynthAudio.I.Play("sting"); }
                else { Toast("Geçersiz kayıt kodu", Palette.Heat); SynthAudio.I.Play("error"); }
            });

            var reset = UIKit.TextButton("Reset", col, "Yeni Ada (Sıfırla)", "buttonRed", null);
            UIKit.LE(reset.gameObject, 64);
            bool armed = false;
            reset.OnClick = () =>
            {
                if (!armed) { armed = true; reset.Label.text = "Emin misin? Tekrar bas!"; return; }
                G.HardReset();
                Toast("Yeni bir ada seni bekliyor!", Palette.Power);
            };

            var credit = UIKit.Text("Credit", col, "WattVerse — tüm grafik ve sesler oyun içinde üretilir.\nYazı tipleri: Pixelify Sans, Press Start 2P (SIL Open Font License).", 18, Palette.TextDim, TextAlignmentOptions.Center);
            credit.textWrappingMode = TextWrappingModes.Normal;
            UIKit.LE(credit.gameObject, 60);

            void Slider(string name, float value, Action<float> onChange)
            {
                var r = UIKit.Rect(name, col); UIKit.LE(r.gameObject, 56);
                var t = UIKit.Text("L", r, name, 26, Palette.Text);
                t.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0.3f, 1), new Vector2(0, 0.5f)); t.rectTransform.offsetMin = Vector2.zero; t.rectTransform.offsetMax = Vector2.zero;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                var bg = UIKit.Img("Bg", r, SpriteLib.Frame("slot"), Color.white, true);
                bg.rectTransform.Anchor(new Vector2(0.3f, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f)); bg.rectTransform.offsetMin = new Vector2(0, -14); bg.rectTransform.offsetMax = new Vector2(0, 14);
                var fillArea = UIKit.Rect("FillArea", bg.transform); fillArea.Fill(6, 6, 6, 6);
                var fill = UIKit.Img("Fill", fillArea, SpriteLib.Solid(), Palette.Power);
                fill.rectTransform.Fill();
                var handleArea = UIKit.Rect("HandleArea", bg.transform); handleArea.Fill(14, 0, 14, 0);
                var handle = UIKit.Img("Handle", handleArea, SpriteLib.Frame("buttonYellow"), Color.white, true);
                handle.rectTransform.sizeDelta = new Vector2(30, 44);
                var sl = bg.gameObject.AddComponent<UnityEngine.UI.Slider>();
                sl.fillRect = fill.rectTransform; sl.handleRect = handle.rectTransform; sl.targetGraphic = handle;
                sl.transition = Selectable.Transition.None;
                sl.minValue = 0; sl.maxValue = 1; sl.value = value;
                sl.onValueChanged.AddListener(v => onChange(v));
            }
        }

        TMP_InputField MakeInput(Transform parent, string placeholder)
        {
            var bg = UIKit.Img("Input", parent, SpriteLib.Frame("slot"), Color.white, true);
            var area = UIKit.Rect("Text Area", bg.transform); area.Fill(14, 8, 14, 8);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = UIKit.Text("Placeholder", area, placeholder, 22, Palette.TextDim.WithA(0.6f));
            ph.rectTransform.Fill(); ph.alignment = TextAlignmentOptions.MidlineLeft;
            var txt = UIKit.Text("Text", area, "", 22, Palette.Text);
            txt.rectTransform.Fill(); txt.alignment = TextAlignmentOptions.MidlineLeft;
            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area; input.textComponent = txt; input.placeholder = ph;
            input.fontAsset = UIKit.Body; input.pointSize = 22;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 0;
            input.selectionColor = Palette.Research.WithA(0.5f);
            input.caretColor = Palette.White;
            return input;
        }

        void BuildWin(RectTransform body)
        {
            var t = UIKit.Text("T", body, "Sıfır-Nokta Kristali çalışıyor!\n\nAdan artık evrenin en parlak enerji merkezi.\nWATTVERSE TAMAMLANDI!\n\nOynamaya devam edip rekorlarını zorlayabilirsin.", 28, Palette.Text, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.Fill(10, 90, 10, 10);
            var b = UIKit.TextButton("Ok", body, "Devam Et", "buttonGreen", CloseWindow, 28);
            ((RectTransform)b.transform).Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0)).Pos(0, 6, 320, 72);
        }

        void BuildOffline(RectTransform body)
        {
            var t = UIKit.Text("T", body,
                $"Sen yokken ({Num.Time(G.OfflineSeconds)}) adan çalışmaya devam etti:\n\n<color={H(Palette.Money)}>+{Num.Money(G.OfflineMoney)}</color>     <color={H(Palette.Research)}>+{Num.Fmt(G.OfflineRp)} AP</color>",
                28, Palette.Text, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.Fill(10, 90, 10, 10);
            var b = UIKit.TextButton("Ok", body, "Harika!", "buttonGreen", CloseWindow, 28);
            ((RectTransform)b.transform).Anchor(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0)).Pos(0, 6, 300, 72);
        }

        // ================================================================ title + keys
        void BuildTitle()
        {
            title = UIKit.Rect("Title", overlayLayer);
            title.Fill();
            var scrim = UIKit.Img("Scrim", title, SpriteLib.Solid(), Palette.Outline.WithA(0.45f), true);
            scrim.rectTransform.Fill();
            var btn = scrim.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(StartGame);

            var logo = UIKit.Rect("Logo", title);
            logo.Anchor(new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f)).Pos(0, 0, 1400, 200);
            var shadow = UIKit.Text("Shadow", logo, "WATTVERSE", 110, Palette.Outline, TextAlignmentOptions.Center, true);
            shadow.rectTransform.Fill(); shadow.rectTransform.anchoredPosition = new Vector2(8, -8);
            var main = UIKit.Text("Main", logo, "WATTVERSE", 110, Palette.Power, TextAlignmentOptions.Center, true);
            main.rectTransform.Fill();
            var bolt1 = UIKit.Icon(logo, SpriteLib.Icon("power"), 120); bolt1.rectTransform.anchoredPosition = new Vector2(-640, 0);
            var bolt2 = UIKit.Icon(logo, SpriteLib.Icon("power"), 120); bolt2.rectTransform.anchoredPosition = new Vector2(640, 0);

            var sub = UIKit.Text("Sub", title, "ADA ENERJİ İMPARATORLUĞU", 30, Palette.White, TextAlignmentOptions.Center, true);
            sub.rectTransform.Anchor(new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f)).Pos(0, -130, 1400, 50);
            var prompt = UIKit.Text("Prompt", title, "BAŞLAMAK İÇİN TIKLA", 26, Palette.White, TextAlignmentOptions.Center, true);
            prompt.rectTransform.Anchor(new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.5f)).Pos(0, 0, 1200, 50);
            prompt.characterSpacing = 8;
        }

        public void StartGame()
        {
            if (started) return;
            started = true;
            StartCoroutine(StartRoutine());
        }

        IEnumerator StartRoutine()
        {
            SynthAudio.I.SetVolumes(G.S.musicVol, G.S.sfxVol);
            SynthAudio.I.StartLoops();
            SynthAudio.I.Play("sting", 0f);
            yield return Ease.Tween(0.3f, k => fade.color = Palette.Outline.WithA(k), Ease.Linear);
            Destroy(title.gameObject); title = null;
            hudLayer.gameObject.SetActive(true);
            Relayout();
            yield return Ease.Tween(0.3f, k => fade.color = Palette.Outline.WithA(1 - k), Ease.Linear);
            if (G.OfflineSeconds > 0 && (G.OfflineMoney > 0 || G.OfflineRp > 0)) OpenWindow("offline");
            else if (!G.S.helpSeen) { G.S.helpSeen = true; OpenWindow("help"); }
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null || !started) return;
            if (EventSystemHasInputFocus()) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (openWindow != null) CloseWindow();
                else if (Map.Tool != WattVerse.Tool.Inspect) SetTool(WattVerse.Tool.Inspect);
                else OpenWindow("menu");
            }
            if (kb.bKey.wasPressedThisFrame) { buildOpen = true; ApplyBuildOpen(); SetTool(WattVerse.Tool.Build); }
            if (kb.uKey.wasPressedThisFrame) ToggleWindow("up");
            if (kb.rKey.wasPressedThisFrame) ToggleWindow("research");
            if (kb.hKey.wasPressedThisFrame) ToggleWindow("help");
            if (kb.xKey.wasPressedThisFrame) SetTool(Map.Tool == WattVerse.Tool.Remove ? WattVerse.Tool.Inspect : WattVerse.Tool.Remove);
            if (kb.spaceKey.wasPressedThisFrame) DoSell();
        }

        static bool EventSystemHasInputFocus()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var f = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            return f != null && f.isFocused;
        }
    }
}

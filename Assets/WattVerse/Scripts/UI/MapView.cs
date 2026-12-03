using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WattVerse
{
    public enum Tool { Inspect, Build, Remove }

    // The island: animated sea, baked terrain texture, one CellView per tile, pointer input.
    public class MapView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform Root;      // the map rect (W*cell x H*cell), shaken by FX
        public float Cell;
        public int Hover = -1;
        public Tool Tool = Tool.Inspect;
        public int BuildComp = 0;
        public event Action<int> HoverChanged;

        RawImage water, terrainImg;
        Texture2D terrainTex;
        CellView[] cells;
        Image cursor, ghost;
        // view: the map can be zoomed (pinch / wheel) and panned (drag); a tap builds
        public float Zoom = 1.3f;
        Vector2 pan;
        Rect area;
        bool pressed, dragging;
        int pressCell = -1;
        float pinchDist;
        GameManager G => GameManager.I;

        public void Build(RectTransform parent)
        {
            // sea fills the whole screen behind everything
            water = new GameObject("Sea", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            water.rectTransform.SetParent(parent, false);
            water.rectTransform.Fill();
            water.texture = SpriteLib.WaterTexture();
            water.raycastTarget = false;
            water.transform.SetAsFirstSibling();

            Root = UIKit.Rect("Map", transform);
            Root.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            terrainImg = new GameObject("Terrain", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            terrainImg.rectTransform.SetParent(Root, false);
            terrainImg.raycastTarget = true;
            // terrain texture is one tile taller to hold the cliff of the bottom row
            terrainImg.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f));

            var cellLayer = UIKit.Rect("Cells", Root);
            cellLayer.Fill();
            cells = new CellView[GameManager.N];
            for (int i = 0; i < cells.Length; i++)
            {
                var rt = UIKit.Rect("C" + i, cellLayer);
                rt.Anchor(Vector2.zero, Vector2.zero, Vector2.zero);
                cells[i] = rt.gameObject.AddComponent<CellView>();
                cells[i].Init(i);
            }

            ghost = UIKit.Img("Ghost", Root, null, new Color(1, 1, 1, 0.55f));
            ghost.rectTransform.Anchor(Vector2.zero, Vector2.zero, Vector2.zero);
            cursor = UIKit.Img("Cursor", Root, SpriteLib.Cursor(Palette.White));
            cursor.rectTransform.Anchor(Vector2.zero, Vector2.zero, Vector2.zero);

            Rebake();
            G.CellChanged += OnCellChanged;
            G.StateReset += () => { Rebake(); RefreshAll(); };
            RefreshAll();
        }

        // area: where the map may be seen now; fit: the area used to size the tiles (so opening
        // a bottom sheet does not shrink them, the map just becomes scrollable above it)
        public void Layout(Rect area, Rect fit)
        {
            this.area = area;
            float cell = Mathf.Floor(Mathf.Min(fit.width / Defs.W, fit.height / (Defs.H + 0.3f)));
            Cell = Mathf.Max(16, cell);
            Root.sizeDelta = new Vector2(Cell * Defs.W, Cell * Defs.H);
            terrainImg.rectTransform.offsetMin = Vector2.zero;
            terrainImg.rectTransform.offsetMax = Vector2.zero;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = GameManager.X(i), y = GameManager.Y(i);
                var rt = (RectTransform)cells[i].transform;
                rt.anchoredPosition = new Vector2(x * Cell, (Defs.H - 1 - y) * Cell);
                rt.sizeDelta = new Vector2(Cell, Cell);
                cells[i].Layout(Cell);
            }
            ghost.rectTransform.sizeDelta = cursor.rectTransform.sizeDelta = new Vector2(Cell, Cell);
            ApplyView();
        }

        public void Layout(Rect area) => Layout(area, area);

        float MaxZoom => Mathf.Max(1f, 170f / Cell);

        void ApplyView()
        {
            Zoom = Mathf.Clamp(Zoom, 1f, MaxZoom);
            Root.localScale = new Vector3(Zoom, Zoom, 1);
            var size = new Vector2(Root.sizeDelta.x, Root.sizeDelta.y + Cell * 0.3f) * Zoom;
            float lx = Mathf.Max(0, (size.x - area.width) * 0.5f + Cell * 0.5f);
            float ly = Mathf.Max(0, (size.y - area.height) * 0.5f + Cell * 0.5f);
            if (size.x <= area.width) lx = 0;
            if (size.y <= area.height) ly = 0;
            pan.x = Mathf.Clamp(pan.x, -lx, lx);
            pan.y = Mathf.Clamp(pan.y, -ly, ly);
            Root.anchoredPosition = area.center + pan;
            // sea texel matches the island texel size
            var parentRt = (RectTransform)water.transform;
            float texel = Cell * Zoom / 16f;
            var ps = parentRt.rect.size;
            water.uvRect = new Rect(water.uvRect.x, water.uvRect.y, ps.x / (64 * texel), ps.y / (64 * texel));
        }

        // zoom keeping the map point under the pointer still
        public void ZoomAround(Vector2 screen, float factor)
        {
            if (Cell <= 0) return;
            var cam = GetComponentInParent<Canvas>().worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, cam, out var local);
            float before = Zoom;
            Zoom = Mathf.Clamp(Zoom * factor, 1f, MaxZoom);
            pan += local * (before - Zoom);
            ApplyView();
        }

        int[] bakedTerrain;

        void Rebake()
        {
            bakedTerrain = (int[])G.S.terrain.Clone();
            terrainTex = SpriteLib.BakeTerrain(G.S.terrain, Defs.W, Defs.H, terrainTex);
            terrainImg.texture = terrainTex;
        }

        void OnCellChanged(int i)
        {
            if (i < 0) { Rebake(); RefreshAll(); return; }
            cells[i].Refresh(true);
            // terrain only changes when a tree or rock is cleared
            if (bakedTerrain == null || bakedTerrain.Length != G.S.terrain.Length || bakedTerrain[i] != G.S.terrain[i]) Rebake();
        }

        public void RefreshAll() { foreach (var c in cells) c.Refresh(false); }

        public CellView CellAt(int i) => cells[i];

        public Vector2 CellCenterLocal(int i)
        {
            int x = GameManager.X(i), y = GameManager.Y(i);
            return new Vector2((x + 0.5f) * Cell, (Defs.H - 1 - y + 0.5f) * Cell);
        }

        public Vector3 CellWorld(int i) => Root.TransformPoint(CellCenterLocal(i) - Root.rect.size * 0.5f);

        void Update()
        {
            // slow drifting sea
            var uv = water.uvRect;
            uv.x += Time.unscaledDeltaTime * 0.02f;
            uv.y += Mathf.Sin(Time.unscaledTime * 0.5f) * 0.0004f;
            water.uvRect = uv;

            int h = PointerCell();
            if (h != Hover) { Hover = h; HoverChanged?.Invoke(h); }

            // pinch zoom (two fingers)
            var ts = Touchscreen.current;
            int n = 0; Vector2 p0 = default, p1 = default;
            if (ts != null)
                foreach (var t in ts.touches)
                    if (t.press.isPressed) { if (n == 0) p0 = t.position.ReadValue(); else if (n == 1) p1 = t.position.ReadValue(); n++; }
            if (n >= 2)
            {
                float d = (p0 - p1).magnitude;
                if (pinchDist > 0 && d > 1) ZoomAround((p0 + p1) * 0.5f, d / pinchDist);
                pinchDist = d;
                dragging = true;   // a pinch never counts as a tap
            }
            else pinchDist = 0;

            // mouse wheel zoom over the map
            if (Mouse.current != null && Hover >= 0)
            {
                float sc = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(sc) > 0.01f) ZoomAround(Mouse.current.position.ReadValue(), sc > 0 ? 1.12f : 1f / 1.12f);
            }

            UpdateCursor();
        }

        int PointerCell()
        {
            Vector2 screen;
            if (Mouse.current != null) screen = Mouse.current.position.ReadValue();
            else if (Touchscreen.current != null) screen = Touchscreen.current.primaryTouch.position.ReadValue();
            else return -1;
            var cam = GetComponentInParent<Canvas>().worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, cam, out var lp)) return -1;
            lp += Root.rect.size * 0.5f;
            int x = Mathf.FloorToInt(lp.x / Cell), y = Defs.H - 1 - Mathf.FloorToInt(lp.y / Cell);
            if (x < 0 || y < 0 || x >= Defs.W || y >= Defs.H) return -1;
            if (EventSystem.current != null && IsOverOtherUI()) return -1;
            return y * Defs.W + x;
        }

        bool IsOverOtherUI()
        {
            var es = EventSystem.current;
            if (Mouse.current == null) return false;
            var data = new PointerEventData(es) { position = Mouse.current.position.ReadValue() };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            es.RaycastAll(data, hits);
            return hits.Count > 0 && hits[0].gameObject != terrainImg.gameObject;
        }

        void UpdateCursor()
        {
            bool show = Hover >= 0;
            cursor.enabled = show;
            ghost.enabled = false;
            if (!show) return;
            var pos = CellCenterLocal(Hover) - new Vector2(Cell, Cell) * 0.5f;
            cursor.rectTransform.anchoredPosition = pos;
            var s = G.S;
            var cell = s.cells[Hover];
            var terr = G.TerrainAt(Hover);
            Color col = Palette.White;
            if (Tool == Tool.Remove) col = cell.id >= 0 ? Palette.Danger : Palette.TextDim;
            else if (terr == Terrain.Tree || terr == Terrain.Rock) col = s.money >= G.ClearCost(Hover) ? Palette.Money : Palette.Heat;
            else if (Tool == Tool.Build && terr == Terrain.Grass && cell.id < 0)
            {
                var d = Defs.Comps[BuildComp];
                col = s.money >= d.Cost ? Palette.Power : Palette.Heat;
                ghost.enabled = true;
                ghost.sprite = SpriteLib.ForComp(d);
                ghost.rectTransform.anchoredPosition = pos;
                ghost.color = s.money >= d.Cost ? new Color(1, 1, 1, 0.6f) : new Color(1, 0.5f, 0.5f, 0.45f);
            }
            else if (terr == Terrain.Water) col = Palette.TextDim.WithA(0.4f);
            cursor.sprite = SpriteLib.Cursor(col);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.04f;
            cursor.rectTransform.localScale = Vector3.one * pulse;
        }

        public void OnPointerDown(PointerEventData e)
        {
            int i = PointerCellFrom(e);
            if (e.button == PointerEventData.InputButton.Right) { if (i >= 0) Apply(i, e.button, false); return; }
            if (e.button != PointerEventData.InputButton.Left) return;
            pressed = true; dragging = false; pressCell = i;
        }

        // a tap (press + release without dragging) builds / clears / inspects
        public void OnPointerUp(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (pressed && !dragging)
            {
                int i = PointerCellFrom(e);
                if (i >= 0 && i == pressCell) Apply(i, e.button, false);
            }
            pressed = false;
        }

        public void OnPointerExit(PointerEventData e) { }

        public void OnBeginDrag(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) dragging = true; }

        public void OnDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || pinchDist > 0) return;
            var cam = e.pressEventCamera;
            var parent = (RectTransform)Root.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, cam, out var now);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position - e.delta, cam, out var prev);
            pan += now - prev;
            ApplyView();
        }

        public void OnEndDrag(PointerEventData e) { }

        int PointerCellFrom(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, e.position, e.pressEventCamera, out var lp)) return -1;
            lp += Root.rect.size * 0.5f;
            int x = Mathf.FloorToInt(lp.x / Cell), y = Defs.H - 1 - Mathf.FloorToInt(lp.y / Cell);
            if (x < 0 || y < 0 || x >= Defs.W || y >= Defs.H) return -1;
            return y * Defs.W + x;
        }

        void Apply(int i, PointerEventData.InputButton button, bool dragging)
        {
            var s = G.S;
            var cell = s.cells[i];
            var terr = G.TerrainAt(i);
            var fx = Fx.I;

            if (button == PointerEventData.InputButton.Right || Tool == Tool.Remove)
            {
                if (cell.id >= 0)
                {
                    double r = G.RefundOf(i);
                    G.Remove(i);
                    SynthAudio.I.Play("chop", 0.1f, 0.7f);
                    fx.Burst(CellWorld(i), Palette.MetalDark, 8);
                    if (r > 0) fx.Float(CellWorld(i), "+" + Num.Money(r), Palette.Money);
                }
                return;
            }

            if (terr == Terrain.Tree || terr == Terrain.Rock)
            {
                double cost = G.ClearCost(i);
                if (G.ClearTerrain(i))
                {
                    SynthAudio.I.Play("chop");
                    fx.Burst(CellWorld(i), terr == Terrain.Tree ? Palette.Pine : Palette.RockLight, 14);
                    fx.Float(CellWorld(i), "-" + Num.Money(cost), Palette.Heat);
                }
                else if (!dragging) { SynthAudio.I.Play("error"); fx.Float(CellWorld(i), "Para yetmiyor", Palette.Heat); }
                return;
            }
            if (terr == Terrain.Water) return;

            if (cell.id >= 0)
            {
                if (cell.spent)
                {
                    if (G.Refuel(i)) { SynthAudio.I.Play("refuel"); fx.Pop(cells[i].Building.rectTransform); fx.Burst(CellWorld(i), Palette.Power, 8); }
                    else if (!dragging) SynthAudio.I.Play("error");
                }
                return;
            }

            if (Tool == Tool.Build)
            {
                var d = Defs.Comps[BuildComp];
                var res = G.Place(i, BuildComp);
                if (res == GameManager.PlaceResult.Ok)
                {
                    SynthAudio.I.Play("place");
                    fx.Pop(cells[i].Building.rectTransform);
                    fx.Burst(CellWorld(i), Palette.GrassLight, 10);
                }
                else if (!dragging)
                {
                    SynthAudio.I.Play("error");
                    if (res == GameManager.PlaceResult.NoMoney) fx.Float(CellWorld(i), "Para yetmiyor", Palette.Heat);
                }
            }
        }
    }
}

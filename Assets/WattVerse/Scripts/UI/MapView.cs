using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WattVerse
{
    public enum Tool { Inspect, Build, Remove }

    // The island: animated sea, baked terrain texture, one CellView per tile, pointer input.
    public class MapView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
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
        bool painting;
        PointerEventData.InputButton paintButton;
        int lastPainted = -1;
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

        public void Layout(Rect area)
        {
            float cell = Mathf.Floor(Mathf.Min(area.width / Defs.W, area.height / (Defs.H + 0.3f)));
            Cell = Mathf.Max(16, cell);
            Root.sizeDelta = new Vector2(Cell * Defs.W, Cell * Defs.H);
            Root.anchoredPosition = area.center;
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
            // sea texel matches island texel size
            var parentRt = (RectTransform)water.transform;
            float texel = Cell / 16f;
            var size = parentRt.rect.size;
            water.uvRect = new Rect(water.uvRect.x, water.uvRect.y, size.x / (64 * texel), size.y / (64 * texel));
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

            if (painting)
            {
                bool held = paintButton == PointerEventData.InputButton.Right
                    ? Mouse.current != null && Mouse.current.rightButton.isPressed
                    : (Mouse.current != null && Mouse.current.leftButton.isPressed) || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
                if (!held) painting = false;
                else if (Hover >= 0 && Hover != lastPainted) Apply(Hover, paintButton, true);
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
            if (i < 0) return;
            painting = true;
            paintButton = e.button;
            lastPainted = -1;
            Apply(i, e.button, false);
        }

        public void OnPointerUp(PointerEventData e) { painting = false; }
        public void OnPointerExit(PointerEventData e) { }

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
            lastPainted = i;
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

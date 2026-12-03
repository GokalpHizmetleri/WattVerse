using UnityEngine;
using UnityEngine.UI;

namespace WattVerse
{
    // One tile's building: animated sprite, life bar (generators), heat bar, overheat warning, spent state.
    public class CellView : MonoBehaviour
    {
        public Image Building;
        Image shadow;
        Image lifeBg, lifeFill, heatBg, heatFill, warn, spentIcon;
        int index;
        float cell = 64, phase, smokeTimer;
        GameManager G => GameManager.I;

        public void Init(int i)
        {
            index = i;
            phase = (i * 0.618f) % 1f;
            shadow = UIKit.Img("Shadow", transform, SpriteLib.BuildingShadow());
            shadow.rectTransform.Fill();
            shadow.enabled = false;
            Building = UIKit.Img("B", transform, null);
            Building.rectTransform.Fill();
            warn = UIKit.Img("Warn", transform, SpriteLib.Solid(), Palette.Heat.WithA(0f));
            warn.rectTransform.Fill();
            lifeBg = UIKit.Img("LifeBg", transform, SpriteLib.Solid(), Palette.Outline);
            lifeFill = UIKit.Img("LifeFill", lifeBg.transform, SpriteLib.Solid(), Palette.Power);
            heatBg = UIKit.Img("HeatBg", transform, SpriteLib.Solid(), Palette.Outline);
            heatFill = UIKit.Img("HeatFill", heatBg.transform, SpriteLib.Solid(), Palette.Heat);
            spentIcon = UIKit.Img("Spent", transform, SpriteLib.Icon("auto"));
            spentIcon.enabled = false;
            Building.enabled = false;
            lifeBg.gameObject.SetActive(false);
            heatBg.gameObject.SetActive(false);
            foreach (var bar in new[] { lifeFill, heatFill })
            {
                bar.rectTransform.anchorMin = Vector2.zero; bar.rectTransform.anchorMax = new Vector2(1, 1);
                bar.rectTransform.pivot = new Vector2(0, 0.5f);
            }
        }

        public void Layout(float c)
        {
            cell = c;
            float px = c / 16f;
            Bar(lifeBg, lifeFill, 1, px);
            Bar(heatBg, heatFill, 4, px);
            var s = spentIcon.rectTransform;
            // small refuel badge in the top-right corner
            s.anchorMin = s.anchorMax = new Vector2(1f, 1f);
            s.pivot = new Vector2(1f, 1f);
            s.anchoredPosition = new Vector2(-px, -px);
            s.sizeDelta = new Vector2(c * 0.42f, c * 0.42f);
        }

        void Bar(Image bg, Image fill, int rowFromBottom, float px)
        {
            var r = bg.rectTransform;
            r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0);
            r.offsetMin = new Vector2(px * 2, px * rowFromBottom);
            r.offsetMax = new Vector2(-px * 2, px * (rowFromBottom + 2));
            fill.rectTransform.offsetMin = new Vector2(px * 0.5f, px * 0.5f);
            fill.rectTransform.offsetMax = new Vector2(-px * 0.5f, -px * 0.5f);
        }

        public void Refresh(bool changed)
        {
            var c = G.S.cells[index];
            bool has = c.id >= 0;
            Building.enabled = has;
            shadow.enabled = has;
            if (!has)
            {
                lifeBg.gameObject.SetActive(false); heatBg.gameObject.SetActive(false); spentIcon.enabled = false;
                warn.color = Palette.Heat.WithA(0);
                return;
            }
            var d = Defs.Comps[c.id];
            Building.sprite = SpriteLib.ForComp(d, 0);
            Building.color = c.spent ? new Color(0.62f, 0.64f, 0.7f, 0.8f) : Color.white;
            spentIcon.enabled = c.spent;
            UpdateBars();
        }

        void UpdateBars()
        {
            var c = G.S.cells[index];
            if (c.id < 0) return;
            var d = Defs.Comps[c.id];
            bool gen = d.Cat == Cat.Generator && !c.spent;
            if (lifeBg.gameObject.activeSelf != gen) lifeBg.gameObject.SetActive(gen);
            if (gen) SetFill(lifeFill, (float)(c.life / G.MaxLife(d)));
            bool heatful = (d.HoldsHeat || d.MakesHeat) && !c.spent;
            float hr = heatful ? (float)(c.heat / G.HeatCapOf(d)) : 0f;
            bool showHeat = heatful && (d.HoldsHeat || hr > 0.01f);
            if (heatBg.gameObject.activeSelf != showHeat) heatBg.gameObject.SetActive(showHeat);
            if (showHeat)
            {
                SetFill(heatFill, hr);
                heatFill.color = hr > 0.75f ? Palette.Danger : hr > 0.4f ? Palette.Heat : Palette.Warm;
            }
            float w = hr > 0.75f ? (0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * 14f)) : 0f;
            warn.color = Palette.Heat.WithA(w);
        }

        static void SetFill(Image fill, float v)
        {
            var r = fill.rectTransform;
            r.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
        }

        void Update()
        {
            var c = G.S.cells[index];
            if (c.id < 0) return;
            var d = Defs.Comps[c.id];
            UpdateBars();
            if (c.spent) { spentIcon.rectTransform.localScale = Vector3.one * (0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * 4)); return; }

            int frames = SpriteLib.Frames(d.Sprite);
            if (frames > 1)
            {
                float fps = d.Sprite == "wind" ? 10f : d.Sprite == "fan" ? 14f : 2.5f;
                if (d.Cat == Cat.Lab && G.S.power < d.PowerUse) fps = 0;
                int f = (int)((Time.time + phase) * fps) % frames;
                Building.sprite = SpriteLib.ForComp(d, f);
            }

            // smoke / steam from heat makers
            if (d.MakesHeat)
            {
                smokeTimer -= Time.deltaTime;
                if (smokeTimer <= 0)
                {
                    smokeTimer = 0.6f + phase * 0.6f;
                    float hr = (float)(c.heat / G.HeatCapOf(d));
                    var col = d.Sprite == "furnace" ? Palette.MetalDark : Palette.White;
                    float sx = d.Sprite == "furnace" ? 0.65f : 0.5f;
                    Fx.I.Smoke(transform.TransformPoint(new Vector3(cell * sx, cell * 0.95f, 0)), Color.Lerp(col, Palette.Heat, hr * 0.6f), cell / 16f);
                }
            }
        }
    }
}

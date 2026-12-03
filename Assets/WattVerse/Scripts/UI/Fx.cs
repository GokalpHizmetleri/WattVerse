using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WattVerse
{
    // Pooled pixel particles, floating numbers, pops, screen shake and flashes.
    public class Fx : MonoBehaviour
    {
        public static Fx I { get; private set; }
        public Transform ShakeTarget;
        public float PixelSize = 4f;

        class P { public RectTransform rt; public Image img; public Vector2 v; public float life, max, size, grav, drag; public bool alive; }
        class F { public TextMeshProUGUI t; public float life, max; public Vector2 start; public bool alive; }

        readonly List<P> parts = new List<P>();
        readonly List<F> floats = new List<F>();
        RectTransform layer;
        Image flash;
        float shake;

        public void Init(RectTransform fxLayer, Image flashOverlay)
        {
            I = this;
            layer = fxLayer;
            flash = flashOverlay;
            for (int i = 0; i < 220; i++)
            {
                var img = UIKit.Img("p", layer, SpriteLib.Solid());
                img.gameObject.SetActive(false);
                parts.Add(new P { rt = img.rectTransform, img = img });
            }
            for (int i = 0; i < 40; i++)
            {
                var t = UIKit.Text("f", layer, "", 30, Palette.White, TextAlignmentOptions.Center);
                t.rectTransform.sizeDelta = new Vector2(400, 50);
                t.gameObject.SetActive(false);
                floats.Add(new F { t = t });
            }
        }

        Vector2 Local(Vector3 world) => layer.InverseTransformPoint(world);

        P Get()
        {
            foreach (var p in parts) if (!p.alive) return p;
            return parts[Random.Range(0, parts.Count)];
        }

        void Spawn(Vector2 pos, Vector2 v, Color c, float life, float size, float grav, float drag)
        {
            var p = Get();
            p.alive = true; p.v = v; p.life = 0; p.max = life; p.size = size; p.grav = grav; p.drag = drag;
            p.rt.anchoredPosition = pos;
            p.rt.sizeDelta = new Vector2(size, size);
            p.img.color = c;
            p.rt.gameObject.SetActive(true);
            p.rt.SetAsLastSibling();
        }

        public void Burst(Vector3 world, Color c, int count, float speed = 1f)
        {
            var pos = Local(world);
            float px = PixelSize;
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a) + 0.6f) * Random.Range(80f, 260f) * speed;
                var col = Random.value < 0.3f ? Color.Lerp(c, Palette.White, 0.5f) : c;
                Spawn(pos, v, col, Random.Range(0.35f, 0.7f), px * Random.Range(1, 3), -700f, 1.5f);
            }
        }

        public void Explosion(Vector3 world)
        {
            var pos = Local(world);
            float px = PixelSize;
            for (int i = 0; i < 36; i++)
            {
                float a = Random.value * Mathf.PI * 2;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(120f, 420f);
                Color c = i % 3 == 0 ? Palette.Power : i % 3 == 1 ? Palette.Warm : Palette.Heat;
                Spawn(pos, v, c, Random.Range(0.4f, 0.8f), px * Random.Range(2, 4), -300f, 2.5f);
            }
            for (int i = 0; i < 10; i++)
                Spawn(pos + Random.insideUnitCircle * px * 4, new Vector2(Random.Range(-30f, 30f), Random.Range(40f, 90f)), Palette.MetalDark, 1.2f, px * 3, 0, 0.5f);
            Shake(14f);
            Flash(Palette.Warm, 0.35f);
        }

        public void Smoke(Vector3 world, Color c, float px)
        {
            var pos = Local(world);
            Spawn(pos, new Vector2(Random.Range(-8f, 8f), Random.Range(30f, 50f)), c.WithA(0.8f), 1.4f, px * 2, 0f, 0.2f);
        }

        public void Coin(Vector3 world)
        {
            var pos = Local(world);
            Spawn(pos, new Vector2(Random.Range(-20f, 20f), 160f), Palette.Money, 0.6f, PixelSize * 2, -380f, 0.5f);
        }

        public void Float(Vector3 world, string text, Color c, float size = 30)
        {
            F f = null;
            foreach (var x in floats) if (!x.alive) { f = x; break; }
            if (f == null) f = floats[0];
            f.alive = true; f.life = 0; f.max = 0.9f;
            f.start = Local(world);
            f.t.text = text; f.t.color = c; f.t.fontSize = size;
            f.t.rectTransform.anchoredPosition = f.start;
            f.t.gameObject.SetActive(true);
            f.t.transform.SetAsLastSibling();
        }

        public void Pop(RectTransform rt, float amount = 0.3f)
        {
            if (rt == null) return;
            StartCoroutine(PopRoutine(rt, amount));
        }

        IEnumerator PopRoutine(RectTransform rt, float amount)
        {
            yield return Ease.Tween(0.18f, k => rt.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI)), Ease.OutCubic);
            rt.localScale = Vector3.one;
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        public void Flash(Color c, float alpha = 0.6f)
        {
            StopCoroutine("FlashRoutine");
            StartCoroutine(FlashRoutine(c, alpha));
        }

        IEnumerator FlashRoutine(Color c, float alpha)
        {
            flash.enabled = true;
            yield return Ease.Tween(0.25f, k => flash.color = c.WithA(alpha * (1 - k)), Ease.OutCubic);
            flash.enabled = false;
        }

        // confetti for milestones
        public void Confetti(int count = 50)
        {
            var size = layer.rect.size;
            Color[] cols = { Palette.Power, Palette.Money, Palette.Research, Palette.Heat, Palette.Purple };
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector2(Random.Range(-size.x * 0.3f, size.x * 0.3f), -size.y * 0.1f);
                var v = new Vector2(Random.Range(-250f, 250f), Random.Range(500f, 900f));
                Spawn(pos, v, cols[i % cols.Length], Random.Range(1.2f, 1.8f), PixelSize * 2, -900f, 0.8f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in parts)
            {
                if (!p.alive) continue;
                p.life += dt;
                if (p.life >= p.max) { p.alive = false; p.rt.gameObject.SetActive(false); continue; }
                p.v.y += p.grav * dt;
                p.v *= 1f / (1f + p.drag * dt);
                p.rt.anchoredPosition += p.v * dt;
                float k = 1f - p.life / p.max;
                float s = Mathf.Max(PixelSize, Mathf.Round(p.size * Mathf.Lerp(0.4f, 1f, k) / PixelSize) * PixelSize);
                p.rt.sizeDelta = new Vector2(s, s);
                var c = p.img.color; c.a = Mathf.Min(1f, k * 2f); p.img.color = c;
            }
            foreach (var f in floats)
            {
                if (!f.alive) continue;
                f.life += dt;
                float k = f.life / f.max;
                if (k >= 1) { f.alive = false; f.t.gameObject.SetActive(false); continue; }
                f.t.rectTransform.anchoredPosition = f.start + new Vector2(0, Ease.OutCubic(k) * 70f);
                f.t.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            }
            if (ShakeTarget != null)
            {
                if (shake > 0.1f)
                {
                    ShakeTarget.localPosition = new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0);
                    shake = Mathf.Lerp(shake, 0, dt * 10f);
                }
                else ShakeTarget.localPosition = Vector3.zero;
            }
        }
    }
}

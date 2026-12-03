using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WattVerse
{
    // Small factory for the code-built pixel UI.
    public static class UIKit
    {
        static TMP_FontAsset body, title;
        public static TMP_FontAsset Body => body ? body : body = Resources.Load<TMP_FontAsset>("Fonts/PixelifySans SDF");
        public static TMP_FontAsset Title => title ? title : title = Resources.Load<TMP_FontAsset>("Fonts/PressStart2P SDF");

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Anchor(this RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
            return rt;
        }

        public static RectTransform Pos(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color? color = null, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Panel(string name, Transform parent, string frame = "window", bool raycast = true)
            => Img(name, parent, SpriteLib.Frame(frame), Color.white, raycast);

        public static Image Icon(Transform parent, Sprite s, float size)
        {
            var img = Img("Icon", parent, s);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.preserveAspect = true;
            return img;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool titleFont = false)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = titleFont ? Title : Body;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static PixelButton Button(string name, Transform parent, string frame, Action onClick)
        {
            var img = Panel(name, parent, frame, true);
            var b = img.gameObject.AddComponent<PixelButton>();
            b.Init(img, frame, onClick);
            return b;
        }

        public static PixelButton TextButton(string name, Transform parent, string label, string frame, Action onClick, float size = 26)
        {
            var b = Button(name, parent, frame, onClick);
            var t = Text("Label", b.Content, label, size, Palette.Text, TextAlignmentOptions.Center);
            t.rectTransform.Fill(6, 4, 6, 4);
            b.Label = t;
            return b;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, RectOffset pad = null, bool expandW = true)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = pad ?? new RectOffset(0, 0, 0, 0);
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = expandW; v.childForceExpandHeight = false;
            return v;
        }

        public static LayoutElement LE(GameObject go, float prefH = -1, float prefW = -1, float flexW = -1)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (prefH >= 0) le.preferredHeight = prefH;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        // scrollable vertical list; returns the content transform
        public static RectTransform ScrollList(Transform parent, out ScrollRect scroll)
        {
            var view = Img("Scroll", parent, SpriteLib.Solid(), new Color(0, 0, 0, 0), true);
            view.rectTransform.Fill();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view.rectTransform;
            view.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", view.transform);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            VLayout(content.gameObject, 8, new RectOffset(4, 12, 4, 4));
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }

    // Beveled pixel button: sinks 4px on press, brightens on hover, plays a click.
    public class PixelButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform Content;
        public TextMeshProUGUI Label;
        public Action OnClick;
        public Action OnHover, OnUnhover;
        public bool Interactable = true;
        public bool Selected;
        Image img;
        string frame;
        bool down, over;

        public void Init(Image image, string frameName, Action onClick)
        {
            img = image; frame = frameName; OnClick = onClick;
            Content = UIKit.Rect("Content", transform);
            Content.Fill();
        }

        public void SetFrame(string f) { frame = f; Refresh(); }

        public void Refresh()
        {
            if (img == null) return;
            bool sunk = (down && Interactable) || Selected;
            string f = !Interactable ? "buttonGray" : sunk ? "buttonDown" : (over && frame == "button") ? "buttonHover" : frame;
            img.sprite = SpriteLib.Frame(f);
            Content.anchoredPosition = sunk ? new Vector2(0, -3) : Vector2.zero;
            if (Label) Label.alpha = Interactable ? 1f : 0.6f;
        }

        public void OnPointerDown(PointerEventData e) { if (e.button != PointerEventData.InputButton.Left) return; down = true; Refresh(); }
        public void OnPointerUp(PointerEventData e) { down = false; Refresh(); }
        public void OnPointerEnter(PointerEventData e) { over = true; Refresh(); OnHover?.Invoke(); }
        public void OnPointerExit(PointerEventData e) { over = false; down = false; Refresh(); OnUnhover?.Invoke(); }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (!Interactable) { SynthAudio.I?.Play("error"); return; }
            SynthAudio.I?.Play("click");
            StartCoroutine(Ease.Tween(0.15f, k => transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(k * Mathf.PI)), Ease.Linear));
            OnClick?.Invoke();
        }

        void OnDisable() { down = false; over = false; transform.localScale = Vector3.one; }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TankCommander
{
    /// <summary>
    /// On-screen analog stick. Each stick tracks its own pointer id, so two sticks
    /// (move + turret) work simultaneously with multitouch.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }

        RectTransform area, handle;
        Image background;
        Color idleColor, pressedColor;
        float radius;
        int activeId = int.MinValue;

        public static VirtualJoystick Create(Transform parent, string name, Vector2 anchor, Vector2 position, float size, Color color)
        {
            var rt = UIFactory.Rect(parent, name, anchor, anchor, position, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIFactory.Circle;
            img.color = color;

            var js = rt.gameObject.AddComponent<VirtualJoystick>();
            js.area = rt;
            js.background = img;
            js.idleColor = color;
            js.pressedColor = new Color(color.r, color.g, color.b, Mathf.Min(1f, color.a + 0.2f));
            js.radius = size * 0.32f;

            var h = UIFactory.Rect(rt, "Handle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.42f, size * 0.42f));
            var hi = h.gameObject.AddComponent<Image>();
            hi.sprite = UIFactory.Circle;
            hi.color = new Color(1f, 1f, 1f, 0.55f);
            hi.raycastTarget = false;
            js.handle = h;
            return js;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (activeId != int.MinValue) return;
            activeId = e.pointerId;
            background.color = pressedColor;
            UpdateStick(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != activeId) return;
            UpdateStick(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != activeId) return;
            ResetStick();
        }

        void UpdateStick(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out local)) return;
            Vector2 v = local / radius;
            if (v.magnitude > 1f) v.Normalize();
            handle.anchoredPosition = v * radius;
            Value = v.magnitude < 0.12f ? Vector2.zero : v;
        }

        void ResetStick()
        {
            activeId = int.MinValue;
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (background != null) background.color = idleColor;
        }

        void OnDisable()
        {
            ResetStick();
        }
    }

    /// <summary>Round on-screen button with a visible pressed state; reports Held for hold-to-fire use.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held { get; private set; }
        public event System.Action Pressed;

        Image image;
        RectTransform rect;
        Color normalColor, pressedColor;
        bool clickSound;
        int activeId = int.MinValue;

        public static HoldButton Create(Transform parent, string name, string label, Vector2 anchor, Vector2 position,
            float size, Color normal, Color pressed, int fontSize, bool clickSound)
        {
            var rt = UIFactory.Rect(parent, name, anchor, anchor, position, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIFactory.Circle;
            img.color = normal;
            var hb = rt.gameObject.AddComponent<HoldButton>();
            hb.image = img;
            hb.rect = rt;
            hb.normalColor = normal;
            hb.pressedColor = pressed;
            hb.clickSound = clickSound;
            UIFactory.Label(rt, label, fontSize, TextAnchor.MiddleCenter, Color.white);
            return hb;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (activeId != int.MinValue) return;
            activeId = e.pointerId;
            Held = true;
            image.color = pressedColor;
            rect.localScale = new Vector3(0.92f, 0.92f, 1f);
            if (clickSound) ProceduralAudio.PlayClick();
            if (Pressed != null) Pressed();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != activeId) return;
            Release();
        }

        void Release()
        {
            activeId = int.MinValue;
            Held = false;
            if (image != null) image.color = normalColor;
            if (rect != null) rect.localScale = Vector3.one;
        }

        void OnDisable()
        {
            Release();
        }
    }
}

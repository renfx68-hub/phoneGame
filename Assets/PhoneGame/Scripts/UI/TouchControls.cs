using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PhoneGame
{
    /// <summary>Floating virtual joystick: touch anywhere in the left area to move.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const int NoPointer = int.MinValue;

        RectTransform area, bg, handle;
        Vector2 defaultPos;
        float radius = 110f;
        int pointerId = NoPointer;

        public Vector2 Value { get; private set; }

        public static VirtualJoystick Create(RectTransform parent)
        {
            var area = UIFactory.Rect("JoystickArea", parent);
            area.anchorMin = new Vector2(0, 0);
            area.anchorMax = new Vector2(0.4f, 0.7f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            area.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);

            var j = area.gameObject.AddComponent<VirtualJoystick>();
            j.area = area;
            var bgImg = UIFactory.Image("Bg", area, new Color(1, 1, 1, 0.18f), UIFactory.CircleSprite);
            bgImg.raycastTarget = false;
            j.bg = bgImg.rectTransform;
            UIFactory.Place(j.bg, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(250, 230), new Vector2(260, 260));
            var hImg = UIFactory.Image("Handle", j.bg, new Color(1, 1, 1, 0.55f), UIFactory.CircleSprite);
            hImg.raycastTarget = false;
            j.handle = hImg.rectTransform;
            UIFactory.Place(j.handle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            j.defaultPos = j.bg.anchoredPosition;
            return j;
        }

        Vector2 ToAnchored(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local);
            return local - area.rect.min;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != NoPointer) return;
            pointerId = e.pointerId;
            bg.anchoredPosition = ToAnchored(e);
            handle.anchoredPosition = Vector2.zero;
            Value = Vector2.zero;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            Vector2 delta = ToAnchored(e) - bg.anchoredPosition;
            delta = Vector2.ClampMagnitude(delta, radius);
            handle.anchoredPosition = delta;
            Vector2 v = delta / radius;
            Value = v.magnitude < 0.12f ? Vector2.zero : v;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            ResetStick();
        }

        public void ResetStick()
        {
            pointerId = NoPointer;
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (bg != null) bg.anchoredPosition = defaultPos;
        }

        void OnDisable() => ResetStick();
    }

    /// <summary>Full-screen background area: one finger drag rotates the camera, two fingers pinch to zoom.</summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        readonly Dictionary<int, Vector2> pointers = new Dictionary<int, Vector2>();
        float lastPinch;

        public void OnPointerDown(PointerEventData e)
        {
            pointers[e.pointerId] = e.position;
            if (pointers.Count == 2) lastPinch = PinchDistance();
        }

        public void OnPointerUp(PointerEventData e)
        {
            pointers.Remove(e.pointerId);
            if (pointers.Count == 2) lastPinch = PinchDistance();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!pointers.ContainsKey(e.pointerId)) return;
            pointers[e.pointerId] = e.position;
            var cam = CameraController.Instance;
            if (cam == null) return;
            if (pointers.Count == 1)
            {
                cam.AddLook(e.delta);
            }
            else if (pointers.Count >= 2)
            {
                float d = PinchDistance();
                cam.AddZoom((d - lastPinch) / Mathf.Max(1, Screen.height) * 14f);
                lastPinch = d;
            }
        }

        float PinchDistance()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            int i = 0;
            foreach (var p in pointers.Values)
            {
                if (i == 0) a = p; else if (i == 1) b = p; else break;
                i++;
            }
            return Vector2.Distance(a, b);
        }

        void OnDisable() => pointers.Clear();
    }

    /// <summary>On-screen button that reports a held state (for repeat attack) and a press callback.</summary>
    public class ActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }
        public System.Action OnPressed;
        Image img;
        Color baseColor;

        public static ActionButton Create(Transform parent, string label, Color color, Vector2 pos, float size, int fontSize)
        {
            var img = UIFactory.Image("Btn " + label, parent, color, UIFactory.CircleSprite);
            UIFactory.Place(img.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var t = UIFactory.OutlinedText(img.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform);
            var b = img.gameObject.AddComponent<ActionButton>();
            b.img = img;
            b.baseColor = color;
            return b;
        }

        public void OnPointerDown(PointerEventData e)
        {
            Held = true;
            if (img != null) img.color = baseColor * 0.75f;
            OnPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();

        void Release()
        {
            Held = false;
            if (img != null) img.color = baseColor;
        }

        void OnDisable() => Release();
    }
}

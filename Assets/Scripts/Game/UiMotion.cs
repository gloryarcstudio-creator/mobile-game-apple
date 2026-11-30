using UnityEngine;
using UnityEngine.EventSystems;

namespace PipHop
{
    /// <summary>Shrinks a button slightly while a finger is on it and springs it back on release.</summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        // Speed is in "full presses per second": the 6% shrink takes about 1/12 of a second.
        private const float Pressed = .94f, Speed = 12f;
        private float target = 1, current = 1;

        /// <summary>A slow "breathing" swell that draws the eye to the main button of a screen.</summary>
        public bool Breathe;

        public void OnPointerDown(PointerEventData eventData) { target = GameApp.ReducedMotion ? 1 : Pressed; }
        public void OnPointerUp(PointerEventData eventData) { target = 1; }
        public void OnPointerExit(PointerEventData eventData) { target = 1; }

        private void Update()
        {
            bool breathing = Breathe && !GameApp.ReducedMotion && GameApp.CaptureSize.x == 0;
            if (!breathing && Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, Speed * (1 - Pressed) * Time.unscaledDeltaTime);
            float scale = current * (breathing ? 1 + .022f * Mathf.Sin(Time.unscaledTime * 3.4f) : 1);
            transform.localScale = new Vector3(scale, scale, 1);
        }

        private void OnDisable()
        {
            current = target = 1;
            transform.localScale = Vector3.one;
        }
    }

    /// <summary>Fades a freshly opened screen in while it rises a few units into place. Does nothing with reduced motion.</summary>
    public sealed class ScreenIn : MonoBehaviour
    {
        private const float Duration = .18f, Rise = 14f;
        private CanvasGroup group;
        private RectTransform rt;
        private float elapsed;

        private void Awake()
        {
            if (GameApp.ReducedMotion || GameApp.CaptureSize.x > 0) { enabled = false; return; }
            rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float eased = 1 - (1 - t) * (1 - t);
            group.alpha = eased;
            rt.anchoredPosition = new Vector2(0, -Rise * (1 - eased));
            if (t >= 1) enabled = false;
        }
    }

    /// <summary>Fades a dialog in and lets its card grow into place. Does nothing with reduced motion.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        private const float Duration = .16f;
        public RectTransform Card;
        private CanvasGroup group;
        private float elapsed;

        private void Awake()
        {
            if (GameApp.ReducedMotion) { enabled = false; return; }
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float eased = 1 - (1 - t) * (1 - t);
            group.alpha = eased;
            if (Card != null)
            {
                float scale = Mathf.Lerp(.92f, 1, eased);
                Card.localScale = new Vector3(scale, scale, 1);
            }
            if (t >= 1) enabled = false;
        }
    }
}

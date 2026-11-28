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

        public void OnPointerDown(PointerEventData eventData) { target = GameApp.ReducedMotion ? 1 : Pressed; }
        public void OnPointerUp(PointerEventData eventData) { target = 1; }
        public void OnPointerExit(PointerEventData eventData) { target = 1; }

        private void Update()
        {
            if (Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, Speed * (1 - Pressed) * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(current, current, 1);
        }

        private void OnDisable()
        {
            current = target = 1;
            transform.localScale = Vector3.one;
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

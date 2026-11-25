using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// An invisible full-screen graphic behind the HUD. A finger going down on it (that is, anywhere except on
    /// a button) makes Pip hop immediately, without waiting for the finger to lift.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TapCatcher : Graphic, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            if (GameApp.Instance != null) GameApp.Instance.Tap();
        }

        // Nothing to draw; the graphic exists only to receive raycasts.
        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); }
    }
}

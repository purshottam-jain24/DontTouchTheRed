using UnityEngine;
using UnityEngine.EventSystems;

namespace DTTR.Presentation
{
    /// <summary>
    /// Turns touches on the play area into engine taps, in dp relative to the circle layer.
    /// Uses pointer-down (not click) so taps register instantly.
    /// </summary>
    public sealed class PlayAreaInput : MonoBehaviour, IPointerDownHandler
    {
        public RectTransform Layer;
        public System.Action<float, float> OnTap;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Layer == null || OnTap == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Layer, eventData.position, null, out Vector2 local))
            {
                // Layer pivot is bottom-left, so local == engine coordinates.
                OnTap(local.x, local.y);
            }
        }
    }
}

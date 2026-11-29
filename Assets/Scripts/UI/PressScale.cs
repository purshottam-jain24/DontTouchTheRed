using UnityEngine;
using UnityEngine.EventSystems;

namespace DTTR.UI
{
    /// <summary>Buttons shrink slightly while pressed, which makes touches feel responsive.</summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Pressed = 0.96f;
        const float Speed = 0.7f; // scale units per second: about 60 ms to press in

        float _target = 1f;
        float _scale = 1f;

        public void OnPointerDown(PointerEventData e) { _target = Pressed; enabled = true; }
        public void OnPointerUp(PointerEventData e) { _target = 1f; enabled = true; }
        public void OnPointerExit(PointerEventData e) { _target = 1f; enabled = true; }

        void OnDisable()
        {
            _target = _scale = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            _scale = Mathf.MoveTowards(_scale, _target, Speed * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(_scale, _scale, 1f);
            if (Mathf.Approximately(_scale, _target) && _target == 1f) enabled = false;
        }
    }
}

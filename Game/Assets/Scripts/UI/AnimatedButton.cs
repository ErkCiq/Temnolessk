using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    [RequireComponent(typeof(Button)), DisallowMultipleComponent]
    public sealed class AnimatedButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private Button button;
        private Vector3 rest;
        private bool hovered, pressed, selected;
        private void Awake() { button = GetComponent<Button>(); rest = transform.localScale; }
        private void OnDisable() { hovered = pressed = selected = false; transform.localScale = rest; }
        public void OnPointerEnter(PointerEventData e) { hovered = true; }
        public void OnPointerExit(PointerEventData e) { hovered = pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        public void OnSelect(BaseEventData e) { selected = true; }
        public void OnDeselect(BaseEventData e) { selected = pressed = false; }
        private void Update()
        {
            float target = !button.IsInteractable() || ScreenFader.IsBusy ? 1f : pressed ? .98f : hovered || selected ? 1.025f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, rest * target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SphereShotVR
{
    [RequireComponent(typeof(Button))]
    internal sealed class SpatialButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private Button button;
        private bool hovered;
        private bool pressed;
        private Vector3 baseScale;
        private float currentScale = 1f;

        private void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            hovered = pressed = false;
            currentScale = 1f;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            float target = !button.interactable ? 1f : pressed ? 0.985f : hovered ? 1.01f : 1f;
            currentScale = Mathf.MoveTowards(currentScale, target, Time.unscaledDeltaTime * 0.35f);
            transform.localScale = baseScale * currentScale;
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = pressed = false;
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
    }
}

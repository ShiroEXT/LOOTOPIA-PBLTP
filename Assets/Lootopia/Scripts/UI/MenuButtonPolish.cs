using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lootopia
{
    /// <summary>
    /// Smooth unscaled-time hover, controller selection, and click squash-and-stretch polish
    /// for Main Menu buttons without altering layout anchors or colliding with click SFX.
    /// </summary>
    [DisallowMultipleComponent]
    public class MenuButtonPolish : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float hoverScale = 1.045f;
        [SerializeField] private float pressScale = 0.96f;
        [SerializeField] private float smoothSpeed = 16f;

        private Button button;
        private bool isHovered;
        private bool isSelected;
        private bool isPressed;
        private Vector3 baseScale = Vector3.one;
        private bool capturedBaseScale;

        private void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
            capturedBaseScale = true;
        }

        private void OnDisable()
        {
            isHovered = false;
            isSelected = false;
            isPressed = false;
            if (capturedBaseScale) transform.localScale = baseScale;
        }

        private void Update()
        {
            if (!capturedBaseScale)
            {
                baseScale = transform.localScale;
                capturedBaseScale = true;
            }

            bool interactable = button == null || button.IsInteractable();
            float mul = 1f;
            if (interactable)
            {
                if (isPressed) mul = pressScale;
                else if (isHovered || isSelected) mul = hoverScale;
            }

            Vector3 target = baseScale * mul;
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * smoothSpeed));
        }

        public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) => isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => isPressed = false;
        public void OnSelect(BaseEventData eventData) => isSelected = true;
        public void OnDeselect(BaseEventData eventData) => isSelected = false;

        public static MenuButtonPolish Attach(Button btn)
        {
            if (btn == null) return null;
            var p = btn.GetComponent<MenuButtonPolish>();
            if (p == null) p = btn.gameObject.AddComponent<MenuButtonPolish>();
            return p;
        }
    }
}

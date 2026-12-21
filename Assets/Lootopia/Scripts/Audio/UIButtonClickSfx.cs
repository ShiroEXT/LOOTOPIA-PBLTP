using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lootopia
{
    /// <summary>
    /// Reusable, zero-AudioSource click SFX binder for any Unity UI Button.
    /// Guarantees:
    /// - Exactly one listener bound per Button (idempotent across panel open/close cycles).
    /// - Bound immediately on Attach/Awake (never unbound in OnDisable) so click SFX runs
    ///   BEFORE panel-closing or state-disabling button callbacks.
    /// - Never plays when the Button is inactive or non-interactable (disabled).
    /// - Delegates playback to the centralized UIClickAudioSystem.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class UIButtonClickSfx : MonoBehaviour, IPointerDownHandler, IPointerExitHandler, ISubmitHandler
    {
        [SerializeField, Range(0f, 1f)] private float volumeScale = 1f;

        private Button targetButton;
        private bool isBound;
        private bool pointerArmed;

        private void Awake()
        {
            if (targetButton == null) targetButton = GetComponent<Button>();
            Bind();
        }

        private void OnEnable()
        {
            if (targetButton == null) targetButton = GetComponent<Button>();
            Bind();
        }

        private void OnDisable()
        {
            pointerArmed = false;
        }

        private void OnDestroy()
        {
            pointerArmed = false;
            Unbind();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (targetButton == null) targetButton = GetComponent<Button>();
            pointerArmed = targetButton != null && targetButton.IsActive() && targetButton.IsInteractable();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerArmed = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (targetButton == null) targetButton = GetComponent<Button>();
            pointerArmed = targetButton != null && targetButton.IsActive() && targetButton.IsInteractable();
        }

        private void Bind()
        {
            if (isBound || targetButton == null) return;
            targetButton.onClick.AddListener(HandleButtonClick);
            isBound = true;
        }

        private void Unbind()
        {
            if (!isBound || targetButton == null) return;
            targetButton.onClick.RemoveListener(HandleButtonClick);
            isBound = false;
        }

        private void HandleButtonClick()
        {
            bool canPlay = targetButton != null && ((targetButton.IsActive() && targetButton.IsInteractable()) || pointerArmed);
            pointerArmed = false;
            if (!canPlay)
            {
                return;
            }
            UIClickAudioSystem.PlayGlobalClick(volumeScale);
        }

        public static UIButtonClickSfx Attach(Button button, float volumeScale = 1f)
        {
            if (button == null) return null;
            var sfx = button.GetComponent<UIButtonClickSfx>();
            if (sfx == null)
            {
                sfx = button.gameObject.AddComponent<UIButtonClickSfx>();
            }
            sfx.targetButton = button;
            sfx.volumeScale = Mathf.Clamp01(volumeScale);
            sfx.Bind();
            return sfx;
        }
    }
}

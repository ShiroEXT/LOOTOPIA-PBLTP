using UnityEngine;

namespace Lootopia
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ControlsHint : MonoBehaviour
    {
        [SerializeField] private float visibleDuration = 8f;
        [SerializeField] private float fadeDuration = 1.5f;

        private CanvasGroup group;
        private float elapsed;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
        }

        public void ShowBriefly()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1f;
            elapsed = 0f;
            enabled = true;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed <= visibleDuration) return;

            float t = Mathf.Clamp01((elapsed - visibleDuration) / Mathf.Max(0.01f, fadeDuration));
            group.alpha = 1f - t;
            if (t >= 1f)
            {
                enabled = false;
            }
        }
    }
}

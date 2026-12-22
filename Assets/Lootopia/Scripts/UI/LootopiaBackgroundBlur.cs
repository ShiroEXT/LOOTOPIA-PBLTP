using UnityEngine;
using UnityEngine.UI;

namespace Lootopia
{
    /// <summary>
    /// Lightweight separable Gaussian Blur background controller for modal UI panels.
    /// Captures Camera.main once on modal open into a downsampled RenderTexture, blurs it
    /// with 2-pass separable Gaussian (preserving Lootopia city colors without FPS drop),
    /// overlays a soft translucent cream veil, and smoothly fades in/out using unscaled time.
    /// Guarantees single-layer blur (never stacks) and keeps all UI panels/text razor sharp.
    /// </summary>
    public class LootopiaBackgroundBlur : MonoBehaviour
    {
        [SerializeField] private RawImage blurDisplay;
        [SerializeField] private Image creamVeil;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float fadeInDuration = 0.16f;
        [SerializeField] private float fadeOutDuration = 0.13f;
        [SerializeField] private float blurRadius = 1.85f;
        [SerializeField] private int blurIterations = 2;

        private Material blurMat;
        private RenderTexture rtA;
        private RenderTexture rtB;
        private bool targetActive;
        private bool hasCapturedForOpen;
        private int lastW;
        private int lastH;

        public bool IsBlurVisible => targetActive || (canvasGroup != null && canvasGroup.alpha > 0.01f);
        public bool HasCapturedTexture => rtA != null && blurDisplay != null && blurDisplay.texture != null;

        public static LootopiaBackgroundBlur AttachToBackdrop(GameObject backdropGo)
        {
            if (backdropGo == null) return null;
            var existing = backdropGo.GetComponent<LootopiaBackgroundBlur>();
            if (existing != null) return existing;

            var comp = backdropGo.AddComponent<LootopiaBackgroundBlur>();
            comp.BuildLayers(backdropGo.transform);
            return comp;
        }

        private void BuildLayers(Transform parent)
        {
            canvasGroup = parent.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = parent.gameObject.AddComponent<CanvasGroup>();

            // Layer 0: Blurred world RawImage (behind cream veil and all modal windows)
            var blurGo = new GameObject("BlurredCityBg");
            blurGo.transform.SetParent(parent, false);
            blurGo.transform.SetAsFirstSibling();
            var brt = blurGo.AddComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            blurDisplay = blurGo.AddComponent<RawImage>();
            blurDisplay.color = new Color(1f, 1f, 1f, 0f);
            blurDisplay.raycastTarget = false;

            // Layer 1: Soft translucent cream veil (matching Ransel ID / Edukasi ID frosted city backdrop)
            var veilGo = new GameObject("CreamBlurVeil");
            veilGo.transform.SetParent(parent, false);
            veilGo.transform.SetSiblingIndex(1);
            var vrt = veilGo.AddComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            creamVeil = veilGo.AddComponent<Image>();
            creamVeil.color = LootopiaUIDesignSystem.BlurCreamVeil;
            creamVeil.raycastTarget = true;

            // Neutralize any dark tint on the parent Image so cream blur shines cleanly
            var parentImg = parent.GetComponent<Image>();
            if (parentImg != null)
            {
                parentImg.color = new Color(0f, 0f, 0f, 0f);
            }
        }

        public void SetBlurActive(bool active)
        {
            if (active && !targetActive)
            {
                targetActive = true;
                if (!gameObject.activeSelf) gameObject.SetActive(true);
                if (!hasCapturedForOpen)
                {
                    CaptureAndBlurWorld();
                    hasCapturedForOpen = true;
                }
                if (canvasGroup != null)
                {
                    canvasGroup.blocksRaycasts = true;
                    canvasGroup.interactable = true;
                }
            }
            else if (!active)
            {
                targetActive = false;
                hasCapturedForOpen = false;
                if (canvasGroup != null)
                {
                    canvasGroup.blocksRaycasts = false;
                    canvasGroup.interactable = false;
                }
            }
        }

        private void Update()
        {
            if (canvasGroup == null) return;
            float dt = Time.unscaledDeltaTime;
            if (targetActive)
            {
                float step = fadeInDuration > 0.001f ? dt / fadeInDuration : 1f;
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, step);
            }
            else if (canvasGroup.alpha > 0f)
            {
                float step = fadeOutDuration > 0.001f ? dt / fadeOutDuration : 1f;
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, step);
                if (canvasGroup.alpha <= 0.001f)
                {
                    canvasGroup.alpha = 0f;
                    gameObject.SetActive(false);
                }
            }
        }

        public void CaptureAndBlurWorld()
        {
            var cam = Camera.main;
            if (cam == null || blurDisplay == null) return;

            int w = Mathf.Clamp(Screen.width / 4, 240, 512);
            int h = Mathf.Clamp(Screen.height / 4, 135, 288);
            EnsureRenderTextures(w, h);

            // Render world camera directly (ScreenSpaceOverlay Canvas is NOT drawn into camera RT -> UI stays 100% excluded & sharp!)
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rtA;
            cam.Render();
            cam.targetTexture = prevTarget;

            EnsureMaterial();
            if (blurMat != null)
            {
                for (int i = 0; i < Mathf.Clamp(blurIterations, 1, 3); i++)
                {
                    float r = blurRadius * (1f + i * 0.45f);
                    blurMat.SetFloat("_BlurSize", r);
                    blurMat.SetVector("_Direction", new Vector4(1f, 0f, 0f, 0f));
                    Graphics.Blit(rtA, rtB, blurMat);
                    blurMat.SetVector("_Direction", new Vector4(0f, 1f, 0f, 0f));
                    Graphics.Blit(rtB, rtA, blurMat);
                }
            }

            blurDisplay.texture = rtA;
            blurDisplay.color = Color.white;
        }

        private void EnsureRenderTextures(int w, int h)
        {
            if (rtA != null && lastW == w && lastH == h) return;
            ReleaseRenderTextures();
            lastW = w;
            lastH = h;
            rtA = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            rtB = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            rtA.Create();
            rtB.Create();
        }

        private void EnsureMaterial()
        {
            if (blurMat != null) return;
            var shader = Shader.Find("Lootopia/UIGaussianBlur");
            if (shader != null)
            {
                blurMat = new Material(shader);
            }
        }

        private void ReleaseRenderTextures()
        {
            if (rtA != null) { rtA.Release(); Destroy(rtA); rtA = null; }
            if (rtB != null) { rtB.Release(); Destroy(rtB); rtB = null; }
        }

        private void OnDestroy()
        {
            ReleaseRenderTextures();
            if (blurMat != null) Destroy(blurMat);
        }
    }
}

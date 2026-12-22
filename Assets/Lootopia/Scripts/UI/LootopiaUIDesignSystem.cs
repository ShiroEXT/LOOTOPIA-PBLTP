using UnityEngine;
using UnityEngine.UI;

namespace Lootopia
{
    /// <summary>
    /// Centralized Retro Pixel-Art Pastel UI Design System derived directly from
    /// Ransel ID and Edukasi ID reference designs.
    /// Provides exact color tokens, procedural crisp 9-slice fallback sprites,
    /// reusable column dividers, portrait frames, and smooth unscaled panel animations.
    /// </summary>
    public static class LootopiaUIDesignSystem
    {
        // Exact palette sampled from Backpack1.png (Ransel ID) & Sprite-0006.png (Edukasi ID)
        public static readonly Color CreamBg       = new Color32(255, 254, 230, 255); // #FFFEE6
        public static readonly Color SoftPink      = new Color32(255, 173, 189, 255); // #FFADBD
        public static readonly Color RoseHeader    = new Color32(205, 94, 143, 255);  // #CD5E8F
        public static readonly Color DarkNavy      = new Color32(54, 50, 94, 255);    // #36325E
        public static readonly Color NavyDeep      = new Color32(34, 30, 66, 255);    // #221E42
        public static readonly Color ListGray      = new Color32(198, 199, 184, 255); // #C6C7B8
        public static readonly Color PastelGold    = new Color32(248, 211, 134, 255); // #F8D386
        public static readonly Color PastelPeach   = new Color32(255, 229, 186, 255); // #FFE5BA
        public static readonly Color PastelBlue    = new Color32(128, 223, 223, 255); // #80DFDF
        public static readonly Color InkDark       = new Color32(43, 39, 66, 255);    // #2B2742
        public static readonly Color InkMuted      = new Color32(86, 82, 120, 255);   // #565278
        public static readonly Color InkLight      = new Color32(255, 255, 255, 255); // #FFFFFF
        public static readonly Color ProfitGreen   = new Color32(36, 134, 88, 255);   // #248658
        public static readonly Color LossBerry     = new Color32(192, 56, 108, 255);  // #C0386C
        public static readonly Color BlurCreamVeil = new Color(1f, 0.996f, 0.93f, 0.34f);
        public static readonly Color WindowShadow  = new Color(0.14f, 0.12f, 0.25f, 0.45f);

        private static Sprite s_windowCream;
        private static Sprite s_headerPink;
        private static Sprite s_headerRose;
        private static Sprite s_cardPinkFrame;
        private static Sprite s_listSelectedPink;
        private static Sprite s_listNormalGray;
        private static Sprite s_portraitSlot;
        private static Sprite s_navyPill;
        private static Sprite s_closeSquare;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_windowCream = null;
            s_headerPink = null;
            s_headerRose = null;
            s_cardPinkFrame = null;
            s_listSelectedPink = null;
            s_listNormalGray = null;
            s_portraitSlot = null;
            s_navyPill = null;
            s_closeSquare = null;
        }

        public static Sprite WindowCream => s_windowCream != null ? s_windowCream : (s_windowCream = BuildRetroBoxSprite(24, CreamBg, DarkNavy, SoftPink, 2, 1));
        public static Sprite HeaderPink => s_headerPink != null ? s_headerPink : (s_headerPink = BuildRetroBoxSprite(20, SoftPink, DarkNavy, new Color32(255, 206, 217, 255), 2, 1));
        public static Sprite HeaderRose => s_headerRose != null ? s_headerRose : (s_headerRose = BuildRetroBoxSprite(20, RoseHeader, DarkNavy, new Color32(232, 134, 175, 255), 2, 1));
        public static Sprite CardPinkFrame => s_cardPinkFrame != null ? s_cardPinkFrame : (s_cardPinkFrame = BuildRetroBoxSprite(20, CreamBg, SoftPink, CreamBg, 2, 0));
        public static Sprite ListSelectedPink => s_listSelectedPink != null ? s_listSelectedPink : (s_listSelectedPink = BuildRetroBoxSprite(18, SoftPink, DarkNavy, new Color32(255, 210, 220, 255), 2, 1));
        public static Sprite ListNormalGray => s_listNormalGray != null ? s_listNormalGray : (s_listNormalGray = BuildRetroBoxSprite(18, ListGray, DarkNavy, new Color32(224, 225, 214, 255), 2, 1));
        public static Sprite PortraitSlot => s_portraitSlot != null ? s_portraitSlot : (s_portraitSlot = BuildRetroBoxSprite(20, Color.white, DarkNavy, SoftPink, 2, 2));
        public static Sprite NavyPill => s_navyPill != null ? s_navyPill : (s_navyPill = BuildRetroBoxSprite(16, DarkNavy, NavyDeep, new Color32(82, 77, 132, 255), 2, 1));
        public static Sprite CloseSquare => s_closeSquare != null ? s_closeSquare : (s_closeSquare = BuildCloseButtonSprite());

        public static void AddWindowShadow(GameObject panelGo)
        {
            if (panelGo == null) return;
            var sh = panelGo.GetComponent<Shadow>();
            if (sh == null) sh = panelGo.AddComponent<Shadow>();
            sh.effectColor = WindowShadow;
            sh.effectDistance = new Vector2(7f, -7f);
            sh.useGraphicAlpha = true;
        }

        public static GameObject CreateVerticalDivider(Transform parent, string name, float anchorX, float bottomOffset, float topOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(anchorX, 0f);
            rt.anchorMax = new Vector2(anchorX, 1f);
            rt.offsetMin = new Vector2(-4f, bottomOffset);
            rt.offsetMax = new Vector2(4f, topOffset);
            var img = go.AddComponent<Image>();
            img.sprite = NavyPill;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return go;
        }

        private static Sprite BuildRetroBoxSprite(int size, Color fill, Color outerBorder, Color innerHighlight, int outerPx, int innerPx)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isCornerCut = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    if (isCornerCut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    bool isOuter = x < outerPx || x >= size - outerPx || y < outerPx || y >= size - outerPx;
                    if (isOuter)
                    {
                        tex.SetPixel(x, y, outerBorder);
                        continue;
                    }
                    bool isInner = innerPx > 0 && (x < outerPx + innerPx || x >= size - outerPx - innerPx || y < outerPx + innerPx || y >= size - outerPx - innerPx);
                    tex.SetPixel(x, y, isInner ? innerHighlight : fill);
                }
            }
            tex.Apply();
            int b = outerPx + innerPx + 2;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite BuildCloseButtonSprite()
        {
            const int s = 18;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool corner = (x == 0 || x == s - 1) && (y == 0 || y == s - 1);
                    if (corner) { tex.SetPixel(x, y, Color.clear); continue; }
                    bool border = x < 2 || x >= s - 2 || y < 2 || y >= s - 2;
                    if (border) { tex.SetPixel(x, y, DarkNavy); continue; }
                    // Crisp pixel X in center
                    int d1 = Mathf.Abs(x - y);
                    int d2 = Mathf.Abs((x + y) - (s - 1));
                    bool inX = x >= 4 && x <= s - 5 && y >= 4 && y <= s - 5 && (d1 <= 1 || d2 <= 1);
                    tex.SetPixel(x, y, inX ? RoseHeader : Color.white);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    /// <summary>
    /// Smooth, lightweight fade + subtle scale pop animation for retro UI windows.
    /// Runs on unscaled time so Pause and Settings animate smoothly even at Time.timeScale = 0.
    /// </summary>
    public class RetroPanelAnimator : MonoBehaviour
    {
        private CanvasGroup cg;
        private float elapsed;
        private const float Duration = 0.14f;

        private void Awake()
        {
            cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            elapsed = 0f;
            if (cg != null) cg.alpha = 0f;
            transform.localScale = Vector3.one * 0.95f;
        }

        private void Update()
        {
            if (elapsed >= Duration) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float ease = 1f - (1f - t) * (1f - t);
            if (cg != null) cg.alpha = ease;
            transform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, ease);
        }
    }
}

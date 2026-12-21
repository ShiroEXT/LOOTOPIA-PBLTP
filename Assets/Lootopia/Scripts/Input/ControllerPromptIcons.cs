using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lootopia
{
    /// <summary>
    /// Generates crisp, cached 24x24 FilterMode.Point pixel-art controller button icons
    /// matching Lootopia's Pocket GUI dark-indigo (#221E42) outline & pastel palette,
    /// plus clean button label strings for Xbox, PlayStation (DualShock/DualSense), and Generic Gamepads.
    /// </summary>
    public static class ControllerPromptIcons
    {
        private static readonly Color32 OutlineIndigo = new Color32(34, 30, 66, 255);
        private static readonly Color32 InkLight = new Color32(255, 254, 230, 255);
        private static readonly Color32 ShadowTint = new Color32(24, 20, 48, 95);

        private static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();
        private static Sprite s_focusFrameSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticCache()
        {
            IconCache.Clear();
            s_focusFrameSprite = null;
        }

        public static string GetButtonLabel(string controlName, InputDeviceFamily family)
        {
            bool ps = family == InputDeviceFamily.PlayStation;
            switch (controlName)
            {
                case "buttonSouth": return ps ? "Cross" : "A";
                case "buttonEast": return ps ? "Circle" : "B";
                case "buttonWest": return ps ? "Square" : "X";
                case "buttonNorth": return ps ? "Triangle" : "Y";
                case "leftShoulder": return ps ? "L1" : "LB";
                case "rightShoulder": return ps ? "R1" : "RB";
                case "leftTrigger": return ps ? "L2" : "LT";
                case "rightTrigger": return ps ? "R2" : "RT";
                case "start": return ps ? "Options" : "Start";
                case "select": return ps ? "Share" : "View";
                default: return string.IsNullOrEmpty(controlName) ? "Pad" : controlName;
            }
        }

        public static string GetActionLabel(RebindableGamepadAction action)
        {
            var mgr = LootopiaInputManager.EnsureInstance();
            InputDeviceFamily fam = mgr.IsUsingController
                ? mgr.ActiveDeviceFamily
                : (mgr.CurrentGamepad != null ? LootopiaInputManager.ClassifyGamepad(mgr.CurrentGamepad) : InputDeviceFamily.Xbox);
            return GetButtonLabel(mgr.GetBindingControlName(action), fam);
        }

        public static Sprite GetActionIcon(RebindableGamepadAction action)
        {
            var mgr = LootopiaInputManager.EnsureInstance();
            InputDeviceFamily fam = mgr.IsUsingController
                ? mgr.ActiveDeviceFamily
                : (mgr.CurrentGamepad != null ? LootopiaInputManager.ClassifyGamepad(mgr.CurrentGamepad) : InputDeviceFamily.Xbox);
            return GetButtonIcon(mgr.GetBindingControlName(action), fam);
        }

        public static Sprite GetButtonIcon(string controlName, InputDeviceFamily family)
        {
            bool ps = family == InputDeviceFamily.PlayStation;
            string key = (ps ? "PS_" : "XB_") + controlName;
            if (IconCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite created = BuildPixelButtonSprite(controlName, ps);
            IconCache[key] = created;
            return created;
        }

        public static Sprite GetFocusBorderSprite()
        {
            if (s_focusFrameSprite != null) return s_focusFrameSprite;

            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 gold = new Color32(255, 219, 108, 255);
            Color32 cyan = new Color32(130, 238, 230, 255);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int d = Mathf.Min(dx, dy);

                    // Cut crisp 1px outer pixel corners
                    if ((x == 0 || x == size - 1) && (y == 0 || y == size - 1))
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d == 0)
                    {
                        tex.SetPixel(x, y, OutlineIndigo);
                    }
                    else if (d == 1 || d == 2)
                    {
                        tex.SetPixel(x, y, d == 1 ? gold : cyan);
                    }
                    else if (d == 3)
                    {
                        tex.SetPixel(x, y, OutlineIndigo);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }
            tex.Apply();
            s_focusFrameSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            return s_focusFrameSprite;
        }

        private static Sprite BuildPixelButtonSprite(string controlName, bool isPlayStation)
        {
            const int w = 24;
            const int h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            bool isFace = controlName == "buttonSouth" || controlName == "buttonEast" ||
                          controlName == "buttonWest" || controlName == "buttonNorth";

            Color32 fill = GetButtonFillColor(controlName, isPlayStation);
            Color32 glyphCol = GetGlyphColor(controlName, isPlayStation);

            if (isFace)
            {
                // Crisp circular pixel badge (radius ~10) with 2px dark indigo outline + top highlight
                for (int y = 1; y < h - 1; y++)
                {
                    for (int x = 1; x < w - 1; x++)
                    {
                        float dx = x - 11.5f;
                        float dy = y - 11.5f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist <= 10.6f)
                        {
                            if (dist >= 8.7f)
                                tex.SetPixel(x, y, OutlineIndigo);
                            else if (y <= 4)
                                tex.SetPixel(x, y, Color32.Lerp(fill, OutlineIndigo, 0.25f));
                            else if (y >= 18)
                                tex.SetPixel(x, y, Color32.Lerp(fill, InkLight, 0.35f));
                            else
                                tex.SetPixel(x, y, fill);
                        }
                    }
                }
                DrawFaceGlyph(tex, controlName, isPlayStation, glyphCol);
            }
            else
            {
                // Crisp rounded pill bumper/trigger badge (22x16)
                for (int y = 4; y <= 19; y++)
                {
                    for (int x = 1; x <= 22; x++)
                    {
                        bool corner = (x == 1 || x == 22) && (y == 4 || y == 19);
                        if (corner) continue;
                        bool border = x == 1 || x == 22 || y == 4 || y == 19 ||
                                      ((x == 2 || x == 21) && (y == 5 || y == 18));
                        tex.SetPixel(x, y, border ? OutlineIndigo : fill);
                    }
                }
                DrawShoulderGlyph(tex, controlName, isPlayStation, glyphCol);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
        }

        private static Color32 GetButtonFillColor(string controlName, bool ps)
        {
            if (ps)
            {
                // Dark slate-navy PlayStation face cap with pastel colored symbol
                if (controlName.StartsWith("button")) return new Color32(48, 46, 86, 255);
                return new Color32(246, 238, 218, 255);
            }

            switch (controlName)
            {
                case "buttonSouth": return new Color32(118, 230, 174, 255); // Mint A
                case "buttonEast": return new Color32(236, 108, 138, 255);  // Berry B
                case "buttonWest": return new Color32(124, 214, 238, 255);  // Cyan X
                case "buttonNorth": return new Color32(250, 212, 114, 255); // Gold Y
                default: return new Color32(246, 238, 218, 255);            // Cream shoulder pill
            }
        }

        private static Color32 GetGlyphColor(string controlName, bool ps)
        {
            if (!ps) return OutlineIndigo;
            switch (controlName)
            {
                case "buttonSouth": return new Color32(130, 206, 255, 255); // Blue Cross
                case "buttonEast": return new Color32(255, 136, 148, 255);  // Coral Circle
                case "buttonWest": return new Color32(255, 170, 224, 255);  // Pink Square
                case "buttonNorth": return new Color32(128, 240, 192, 255); // Mint Triangle
                default: return OutlineIndigo;
            }
        }

        private static void DrawFaceGlyph(Texture2D tex, string ctrl, bool ps, Color32 col)
        {
            if (ps)
            {
                switch (ctrl)
                {
                    case "buttonSouth": // Cross (X)
                        for (int i = -4; i <= 4; i++)
                        {
                            PlotThick(tex, 12 + i, 12 + i, col);
                            PlotThick(tex, 12 + i, 12 - i, col);
                        }
                        break;
                    case "buttonEast": // Circle
                        for (int y = 7; y <= 17; y++)
                            for (int x = 7; x <= 17; x++)
                            {
                                float d = Mathf.Sqrt((x - 12f) * (x - 12f) + (y - 12f) * (y - 12f));
                                if (d >= 3.6f && d <= 5.2f) tex.SetPixel(x, y, col);
                            }
                        break;
                    case "buttonWest": // Square
                        DrawRectBorder(tex, 8, 8, 16, 16, col);
                        DrawRectBorder(tex, 9, 9, 15, 15, col);
                        break;
                    case "buttonNorth": // Triangle
                        DrawLine(tex, 12, 16, 7, 8, col);
                        DrawLine(tex, 12, 16, 17, 8, col);
                        DrawLine(tex, 7, 8, 17, 8, col);
                        break;
                }
                return;
            }

            // Xbox / Generic A B X Y crisp 7x9 pixel glyphs centered at (12,12)
            switch (ctrl)
            {
                case "buttonSouth": // A
                    DrawLine(tex, 9, 8, 12, 16, col);
                    DrawLine(tex, 15, 8, 12, 16, col);
                    DrawLine(tex, 10, 11, 14, 11, col);
                    break;
                case "buttonEast": // B
                    DrawLine(tex, 9, 8, 9, 16, col);
                    DrawLine(tex, 9, 16, 14, 16, col);
                    DrawLine(tex, 9, 12, 14, 12, col);
                    DrawLine(tex, 9, 8, 14, 8, col);
                    DrawLine(tex, 15, 9, 15, 11, col);
                    DrawLine(tex, 15, 13, 15, 15, col);
                    break;
                case "buttonWest": // X
                    for (int i = -4; i <= 4; i++)
                    {
                        PlotThick(tex, 12 + i, 12 + i, col);
                        PlotThick(tex, 12 + i, 12 - i, col);
                    }
                    break;
                case "buttonNorth": // Y
                    DrawLine(tex, 8, 16, 12, 12, col);
                    DrawLine(tex, 16, 16, 12, 12, col);
                    DrawLine(tex, 12, 12, 12, 8, col);
                    break;
            }
        }

        private static void DrawShoulderGlyph(Texture2D tex, string ctrl, bool ps, Color32 col)
        {
            bool left = ctrl.StartsWith("left");
            bool trig = ctrl.Contains("Trigger");
            if (ctrl == "start")
            {
                // Hamburger 3-bars icon
                DrawLine(tex, 7, 15, 16, 15, col);
                DrawLine(tex, 7, 12, 16, 12, col);
                DrawLine(tex, 7, 9, 16, 9, col);
                return;
            }

            // Left char: 'L' or 'R' at x=6..10, y=8..15
            if (left)
            {
                DrawLine(tex, 6, 15, 6, 8, col);
                DrawLine(tex, 6, 8, 10, 8, col);
            }
            else
            {
                DrawLine(tex, 6, 15, 6, 8, col);
                DrawLine(tex, 6, 15, 10, 15, col);
                DrawLine(tex, 10, 14, 10, 12, col);
                DrawLine(tex, 6, 12, 10, 12, col);
                DrawLine(tex, 8, 11, 10, 8, col);
            }

            // Right char at x=13..17, y=8..15
            if (ps)
            {
                if (!trig) // '1'
                {
                    DrawLine(tex, 15, 15, 15, 8, col);
                    DrawLine(tex, 14, 14, 15, 15, col);
                    DrawLine(tex, 13, 8, 17, 8, col);
                }
                else // '2'
                {
                    DrawLine(tex, 13, 15, 17, 15, col);
                    DrawLine(tex, 17, 15, 17, 12, col);
                    DrawLine(tex, 13, 12, 17, 12, col);
                    DrawLine(tex, 13, 12, 13, 8, col);
                    DrawLine(tex, 13, 8, 17, 8, col);
                }
            }
            else
            {
                if (!trig) // 'B'
                {
                    DrawLine(tex, 13, 15, 13, 8, col);
                    DrawLine(tex, 13, 15, 16, 15, col);
                    DrawLine(tex, 13, 12, 16, 12, col);
                    DrawLine(tex, 13, 8, 16, 8, col);
                    DrawLine(tex, 17, 14, 17, 13, col);
                    DrawLine(tex, 17, 11, 17, 9, col);
                }
                else // 'T'
                {
                    DrawLine(tex, 13, 15, 17, 15, col);
                    DrawLine(tex, 15, 15, 15, 8, col);
                }
            }
        }

        private static void PlotThick(Texture2D tex, int x, int y, Color32 col)
        {
            tex.SetPixel(x, y, col);
            tex.SetPixel(x + 1, y, col);
        }

        private static void DrawRectBorder(Texture2D tex, int x0, int y0, int x1, int y1, Color32 col)
        {
            DrawLine(tex, x0, y0, x1, y0, col);
            DrawLine(tex, x0, y1, x1, y1, col);
            DrawLine(tex, x0, y0, x0, y1, col);
            DrawLine(tex, x1, y0, x1, y1, col);
        }

        private static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color32 col)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                tex.SetPixel(x0, y0, col);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }
    }

    /// <summary>
    /// Attaches to a Canvas (Main Menu or HUD_Canvas) and renders a crisp animated pixel-art
    /// golden-cyan focus ring around the currently selected UI control when navigating via controller or keyboard.
    /// </summary>
    public class ControllerFocusHighlight : MonoBehaviour
    {
        private RectTransform canvasRect;
        private RectTransform ringRect;
        private Image ringImage;
        private GameObject lastSelected;
        private float pulseTime;

        public bool IsRingVisible => ringImage != null && ringImage.gameObject.activeSelf;
        public GameObject HighlightedTarget => lastSelected;

        private void Awake()
        {
            canvasRect = GetComponent<RectTransform>();
            BuildRing();
        }

        private void BuildRing()
        {
            var go = new GameObject("ControllerSelectionRing");
            go.transform.SetParent(transform, false);
            ringRect = go.AddComponent<RectTransform>();
            ringImage = go.AddComponent<Image>();
            ringImage.sprite = ControllerPromptIcons.GetFocusBorderSprite();
            ringImage.type = Image.Type.Sliced;
            ringImage.raycastTarget = false;
            go.SetActive(false);
        }

        private void LateUpdate()
        {
            if (ringRect == null || ringImage == null || EventSystem.current == null) return;

            var mgr = LootopiaInputManager.Instance;
            var selGo = EventSystem.current.currentSelectedGameObject;
            bool shouldShow = selGo != null &&
                              selGo.activeInHierarchy &&
                              selGo.transform.IsChildOf(transform) &&
                              (mgr == null || mgr.IsUsingController || UnityEngine.InputSystem.Keyboard.current != null);

            // When using mouse without controller, only show ring if a controller is active so mouse clicks stay clean
            if (mgr != null && !mgr.IsUsingController)
            {
                shouldShow = false;
            }

            if (!shouldShow)
            {
                if (ringImage.gameObject.activeSelf) ringImage.gameObject.SetActive(false);
                lastSelected = null;
                return;
            }

            var targetRt = selGo.GetComponent<RectTransform>();
            var selectable = selGo.GetComponent<Selectable>();
            if (targetRt == null || (selectable != null && !selectable.IsInteractable()))
            {
                if (ringImage.gameObject.activeSelf) ringImage.gameObject.SetActive(false);
                return;
            }

            if (!ringImage.gameObject.activeSelf) ringImage.gameObject.SetActive(true);
            ringRect.SetAsLastSibling();
            lastSelected = selGo;

            pulseTime += Time.unscaledDeltaTime;
            float pad = 6f + Mathf.Sin(pulseTime * 6.5f) * 2.0f;

            Vector3[] corners = new Vector3[4];
            targetRt.GetWorldCorners(corners);
            Vector2 min = WorldToCanvasLocal(corners[0]);
            Vector2 max = WorldToCanvasLocal(corners[2]);

            ringRect.anchorMin = new Vector2(0.5f, 0.5f);
            ringRect.anchorMax = new Vector2(0.5f, 0.5f);
            ringRect.pivot = new Vector2(0.5f, 0.5f);
            ringRect.anchoredPosition = (min + max) * 0.5f;
            ringRect.sizeDelta = new Vector2(Mathf.Abs(max.x - min.x) + pad * 2f, Mathf.Abs(max.y - min.y) + pad * 2f);
        }

        private Vector2 WorldToCanvasLocal(Vector3 worldPos)
        {
            if (canvasRect == null) return worldPos;
            return canvasRect.InverseTransformPoint(worldPos);
        }
    }
}

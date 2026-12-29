using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lootopia
{
    public enum TitleScreenState
    {
        TitleScreenIdle = 0,
        TransitionPlaying = 1,
        MainMenuActive = 2
    }

    /// <summary>
    /// Cinematic Title Screen and Sky-to-City Orthographic Camera descent controller for Lootopia.
    /// Uses exported layers & 16-frame animations from Lootopia_TitleScreen.aseprite
    /// (Background Sky, Decorative Effects, Clouds, Distant City, Lootopia Logo).
    /// Renders crisp Pixelify Sans "PRESS ANY BUTTON TO CONTINUE" with outline, shadow, and gentle fade.
    /// Shows once per app session; returning to MainMenu from gameplay skips straight to MainMenuActive.
    /// </summary>
    [DisallowMultipleComponent]
    public class LootopiaTitleScreenController : MonoBehaviour
    {
        private const string ResourcesFolder = "TitleScreen/";
        private const float AsepriteFrameDuration = 0.11f; // Exact 110ms/frame from Lootopia_TitleScreen.aseprite
        private const int AsepriteFrameCount = 16;

        // Exact pixel-tight union bounding box across all 16 frames of Lootopia Logo (Unity bottom-up rect)
        private static readonly Rect LogoTightRect = new Rect(137f, 178f, 242f, 39f);

        private const float SkyElevationOffset = 11.2f;
        private const float SkyOrthoBonus = 0.6f;
        private const float StartupInputGraceSec = 0.25f;
        private const float PromptFadeOutSec = 0.45f;
        private const float CameraDescentSec = 2.6f;
        private const float MenuFadeInSec = 0.55f;
        private const float CloudHorizontalDriftSpeed = 0.28f;

        private static bool s_hasCompletedTitleIntroThisSession;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionFlag()
        {
            s_hasCompletedTitleIntroThisSession = false;
        }

        public static void ResetTitleIntroForNextLoad()
        {
            s_hasCompletedTitleIntroThisSession = false;
        }

        public TitleScreenState CurrentState { get; private set; } = TitleScreenState.TitleScreenIdle;
        public bool IsBlockingMainMenu => CurrentState != TitleScreenState.MainMenuActive;

        public event Action OnMainMenuRevealed;

        // Camera anchors
        private Camera targetCam;
        private Vector3 cityCamPos;
        private float cityOrthoSize;
        private Vector3 skyCamPos;
        private float skyOrthoSize;

        // World-space sky backdrop layers
        private GameObject skyBackdropRoot;
        private SpriteRenderer skyBgRenderer;
        private SpriteRenderer skySeamRenderer;
        private SpriteRenderer decorRenderer;
        private SpriteRenderer cloudsRenderer;
        private SpriteRenderer distantCityRenderer;

        private Vector3 skyBgBaseLocalPos;
        private Vector3 skySeamBaseLocalPos;
        private Vector3 decorBaseLocalPos;
        private Vector3 cloudsBaseLocalPos;
        private Vector3 distantCityBaseLocalPos;
        private float cloudDriftOffset;

        // Frame sequences loaded from Resources/TitleScreen/
        private Sprite[] decorFrames;
        private Sprite[] cloudFrames;
        private Sprite[] logoFrames;
        private readonly List<Sprite> runtimeSprites = new List<Sprite>();

        // UI overlay elements
        private GameObject titleOverlayGo;
        private CanvasGroup titleOverlayGroup;
        private RectTransform titleLogoRect;
        private Image titleLogoImage;
        private TextMeshProUGUI pressAnyText;
        private float animTime;
        private float idleTimer;
        private int lastFrameIdx = -1;
        private bool initialized;

        // Gated Main Menu UI groups
        private readonly List<CanvasGroup> mainMenuGroups = new List<CanvasGroup>();
        private Coroutine transitionRoutine;

        public void Initialize(params GameObject[] menuUiRoots)
        {
            if (initialized) return;
            initialized = true;

            CacheMainCamera();
            CollectMainMenuGroups(menuUiRoots);

            if (s_hasCompletedTitleIntroThisSession)
            {
                CurrentState = TitleScreenState.MainMenuActive;
                SetMainMenuGroupsVisible(1f, true);
                ApplyCameraState(cityCamPos, cityOrthoSize);
                return;
            }

            CurrentState = TitleScreenState.TitleScreenIdle;
            idleTimer = 0f;
            animTime = 0f;

            LoadTitleSprites();
            BuildWorldSkyBackdrop();
            BuildTitleOverlayUI();

            // Place camera at sky overview & hide Main Menu UI until transition finishes
            ApplyCameraState(skyCamPos, skyOrthoSize);
            SetMainMenuGroupsVisible(0f, false);
        }

        private void CacheMainCamera()
        {
            targetCam = Camera.main;
            if (targetCam == null)
            {
                targetCam = FindFirstObjectByType<Camera>();
            }

            if (targetCam != null)
            {
                cityCamPos = targetCam.transform.position;
                cityOrthoSize = targetCam.orthographic ? targetCam.orthographicSize : 5.6f;
            }
            else
            {
                cityCamPos = new Vector3(0.4f, 3.65f, -10f);
                cityOrthoSize = 5.6f;
            }

            skyCamPos = new Vector3(cityCamPos.x, cityCamPos.y + SkyElevationOffset, cityCamPos.z);
            skyOrthoSize = cityOrthoSize + SkyOrthoBonus;
        }

        private void CollectMainMenuGroups(GameObject[] menuUiRoots)
        {
            mainMenuGroups.Clear();
            if (menuUiRoots == null) return;

            for (int i = 0; i < menuUiRoots.Length; i++)
            {
                var go = menuUiRoots[i];
                if (go == null) continue;
                var cg = go.GetComponent<CanvasGroup>();
                if (cg == null) cg = go.AddComponent<CanvasGroup>();
                mainMenuGroups.Add(cg);
            }
        }

        private void SetMainMenuGroupsVisible(float alpha, bool interactive)
        {
            for (int i = 0; i < mainMenuGroups.Count; i++)
            {
                var cg = mainMenuGroups[i];
                if (cg == null) continue;
                cg.alpha = alpha;
                cg.interactable = interactive;
                cg.blocksRaycasts = interactive;
            }
        }

        private void ApplyCameraState(Vector3 pos, float orthoSize)
        {
            if (targetCam == null) return;
            targetCam.transform.position = pos;
            if (targetCam.orthographic)
            {
                targetCam.orthographicSize = orthoSize;
            }
        }

        private void LoadTitleSprites()
        {
            decorFrames = new Sprite[AsepriteFrameCount];
            cloudFrames = new Sprite[AsepriteFrameCount];
            logoFrames = new Sprite[AsepriteFrameCount];

            for (int i = 0; i < AsepriteFrameCount; i++)
            {
                int frameNum = i + 1;
                decorFrames[i] = LoadFullPointSprite(ResourcesFolder + "Decorative Effects" + frameNum, null);
                cloudFrames[i] = LoadFullPointSprite(ResourcesFolder + "Clouds" + frameNum, null);
                logoFrames[i] = LoadFullPointSprite(ResourcesFolder + "Lootopia Logo" + frameNum, LogoTightRect);
            }
        }

        private Sprite LoadFullPointSprite(string resourcePath, Rect? subRect)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;

            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Rect rect = subRect.HasValue
                ? new Rect(
                    Mathf.Clamp(subRect.Value.x, 0f, tex.width - 1f),
                    Mathf.Clamp(subRect.Value.y, 0f, tex.height - 1f),
                    Mathf.Min(subRect.Value.width, tex.width - subRect.Value.x),
                    Mathf.Min(subRect.Value.height, tex.height - subRect.Value.y))
                : new Rect(0f, 0f, tex.width, tex.height);

            Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 16f, 0u, SpriteMeshType.FullRect);
            sp.name = resourcePath;
            runtimeSprites.Add(sp);
            return sp;
        }

        private Color SampleSkyBottomColor()
        {
            Texture2D tex = Resources.Load<Texture2D>(ResourcesFolder + "Background Sky");
            if (tex != null && tex.isReadable)
            {
                return tex.GetPixel(tex.width / 2, 0);
            }
            // Exact bottom horizon pixel from Lootopia_TitleScreen.aseprite Background Sky
            return new Color32(223, 246, 234, 255);
        }

        private void BuildWorldSkyBackdrop()
        {
            skyBackdropRoot = new GameObject("TitleSkyBackdrop");
            skyBackdropRoot.transform.position = new Vector3(skyCamPos.x, skyCamPos.y, 0f);

            // Match the scene's existing Sky sorting layer when available so layering with MainMenuCityDiorama is clean
            int sortingLayerId = 0;
            GameObject existingSky = GameObject.Find("Sky");
            if (existingSky != null)
            {
                var existingSr = existingSky.GetComponent<SpriteRenderer>();
                if (existingSr != null) sortingLayerId = existingSr.sortingLayerID;
            }

            float aspect = targetCam != null ? Mathf.Max(1.0f, targetCam.aspect) : (16f / 9f);
            float viewH = skyOrthoSize * 2f;
            float viewW = viewH * aspect;

            Sprite skySprite = LoadFullPointSprite(ResourcesFolder + "Background Sky", null);
            Sprite distantSprite = LoadFullPointSprite(ResourcesFolder + "Distant City", null);

            float spriteW = skySprite != null ? skySprite.bounds.size.x : 30f;
            float spriteH = skySprite != null ? skySprite.bounds.size.y : 16.875f;
            float coverScale = Mathf.Max(viewW / spriteW, viewH / spriteH) * 1.04f;
            float placedH = spriteH * coverScale;
            float placedW = spriteW * coverScale;

            // 1. Background Sky (behind title layers, sits cleanly above live city during descent)
            skyBgRenderer = CreateLayerRenderer("Sky_Background", skySprite, sortingLayerId, 200);
            skyBgBaseLocalPos = Vector3.zero;
            skyBgRenderer.transform.localPosition = skyBgBaseLocalPos;
            skyBgRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);

            // 2. Lower seam extension (matches bottom horizon RGB 223,246,234 so descent has zero hard line)
            var seamTex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color horizonCol = SampleSkyBottomColor();
            seamTex.SetPixels(new[] { horizonCol, horizonCol, horizonCol, horizonCol });
            seamTex.Apply();
            Sprite seamSprite = Sprite.Create(seamTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 1f), 1f, 0u, SpriteMeshType.FullRect);
            runtimeSprites.Add(seamSprite);

            skySeamRenderer = CreateLayerRenderer("Sky_HorizonSeam", seamSprite, sortingLayerId, 199);
            skySeamBaseLocalPos = new Vector3(0f, -placedH * 0.5f + 0.08f, 0f);
            skySeamRenderer.transform.localPosition = skySeamBaseLocalPos;
            skySeamRenderer.transform.localScale = new Vector3(Mathf.Max(placedW, viewW) * 0.6f, 10f, 1f);

            // 3. Decorative Effects (16-frame twinkling stars)
            Sprite decor0 = (decorFrames != null && decorFrames.Length > 0) ? decorFrames[0] : null;
            decorRenderer = CreateLayerRenderer("Sky_DecorativeEffects", decor0, sortingLayerId, 202);
            decorBaseLocalPos = Vector3.zero;
            decorRenderer.transform.localPosition = decorBaseLocalPos;
            decorRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);

            // 4. Clouds (16-frame animated clouds + gentle horizontal parallax sway)
            Sprite cloud0 = (cloudFrames != null && cloudFrames.Length > 0) ? cloudFrames[0] : null;
            cloudsRenderer = CreateLayerRenderer("Sky_Clouds", cloud0, sortingLayerId, 204);
            cloudsBaseLocalPos = Vector3.zero;
            cloudsRenderer.transform.localPosition = cloudsBaseLocalPos;
            cloudsRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);

            // 5. Distant City (rooftop silhouettes along the bottom edge of the sky view)
            distantCityRenderer = CreateLayerRenderer("Sky_DistantCity", distantSprite, sortingLayerId, 206);
            distantCityBaseLocalPos = new Vector3(0f, -(placedH - viewH) * 0.18f, 0f);
            distantCityRenderer.transform.localPosition = distantCityBaseLocalPos;
            distantCityRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);
        }

        private SpriteRenderer CreateLayerRenderer(string objName, Sprite sprite, int sortingLayerId, int sortingOrder)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(skyBackdropRoot.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private void BuildTitleOverlayUI()
        {
            titleOverlayGo = new GameObject("TitleScreenOverlay");
            titleOverlayGo.transform.SetParent(transform, false);
            var rt = titleOverlayGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            titleOverlayGroup = titleOverlayGo.AddComponent<CanvasGroup>();
            titleOverlayGroup.alpha = 1f;
            titleOverlayGroup.interactable = false;
            titleOverlayGroup.blocksRaycasts = true; // Absorbs click during TitleScreenIdle so no underlying button triggers

            // Logo image using exact pixel-tight 16-frame animated Lootopia Logo sprite from Aseprite
            var logoGo = new GameObject("TitleLogoImage");
            logoGo.transform.SetParent(titleOverlayGo.transform, false);
            titleLogoRect = logoGo.AddComponent<RectTransform>();
            titleLogoRect.anchorMin = new Vector2(0.5f, 0.68f);
            titleLogoRect.anchorMax = new Vector2(0.5f, 0.68f);
            titleLogoRect.pivot = new Vector2(0.5f, 0.5f);
            titleLogoRect.anchoredPosition = Vector2.zero;
            titleLogoRect.sizeDelta = new Vector2(820f, 132f);

            titleLogoImage = logoGo.AddComponent<Image>();
            titleLogoImage.sprite = (logoFrames != null && logoFrames.Length > 0) ? logoFrames[0] : null;
            titleLogoImage.preserveAspect = true;
            titleLogoImage.raycastTarget = false;

            // Crisp Pixelify Sans prompt: "PRESS ANY BUTTON TO CONTINUE"
            var promptGo = new GameObject("PressAnyButtonText");
            promptGo.transform.SetParent(titleOverlayGo.transform, false);
            var prt = promptGo.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.14f);
            prt.anchorMax = new Vector2(0.5f, 0.14f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(960f, 56f);

            pressAnyText = promptGo.AddComponent<TextMeshProUGUI>();
            pressAnyText.text = "PRESS ANY BUTTON TO CONTINUE";
            pressAnyText.alignment = TextAlignmentOptions.Center;
            LootopiaTypography.ApplyStyle(pressAnyText, LootopiaTextStyle.Heading, 26f);
            pressAnyText.characterSpacing = 3.5f;
            pressAnyText.color = new Color32(255, 248, 231, 255); // Warm cream
            pressAnyText.enableAutoSizing = true;
            pressAnyText.fontSizeMin = 15f;
            pressAnyText.fontSizeMax = 28f;
            pressAnyText.textWrappingMode = TextWrappingModes.NoWrap;
            pressAnyText.overflowMode = TextOverflowModes.Overflow;
            pressAnyText.raycastTarget = false;

            // Dark navy outline + soft drop shadow for sharp legibility over pastel sky
            if (pressAnyText.fontMaterial != null)
            {
                pressAnyText.outlineWidth = 0.22f;
                pressAnyText.outlineColor = new Color32(30, 26, 56, 255);
            }
            var shadow = promptGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.10f, 0.08f, 0.20f, 0.72f);
            shadow.effectDistance = new Vector2(3f, -3f);

            // Place above Main Menu items but below FadeOverlay if present
            Transform fadeTf = transform.Find("FadeOverlay");
            if (fadeTf != null)
            {
                titleOverlayGo.transform.SetSiblingIndex(Mathf.Max(0, fadeTf.GetSiblingIndex()));
            }
            else
            {
                titleOverlayGo.transform.SetAsLastSibling();
            }

            FitOverlayToCanvas();
        }

        private void FitOverlayToCanvas()
        {
            RectTransform canvasRt = transform as RectTransform;
            float cw = canvasRt != null ? canvasRt.rect.width : 1920f;
            float ch = canvasRt != null ? canvasRt.rect.height : 1080f;
            if (cw <= 0f || ch <= 0f) return;

            if (titleLogoRect != null)
            {
                float maxLogoW = Mathf.Clamp(cw * 0.52f, 360f, 920f);
                float maxLogoH = Mathf.Clamp(ch * 0.24f, 62f, 150f);
                float aspect = LogoTightRect.width / LogoTightRect.height; // ~6.205
                float w = maxLogoW;
                float h = w / aspect;
                if (h > maxLogoH)
                {
                    h = maxLogoH;
                    w = h * aspect;
                }
                titleLogoRect.sizeDelta = new Vector2(w, h);
            }

            if (pressAnyText != null)
            {
                var prt = pressAnyText.rectTransform;
                prt.sizeDelta = new Vector2(Mathf.Min(960f, cw * 0.88f), Mathf.Clamp(ch * 0.09f, 40f, 60f));
            }
        }

        private void Update()
        {
            if (CurrentState == TitleScreenState.MainMenuActive) return;

            float dt = Time.unscaledDeltaTime;
            animTime += dt;

            // Advance 16-frame Aseprite animation (110ms/frame)
            UpdateAsepriteAnimations(dt);

            if (CurrentState == TitleScreenState.TitleScreenIdle)
            {
                idleTimer += dt;
                FitOverlayToCanvas();

                // Calm fade pulse for "PRESS ANY BUTTON TO CONTINUE"
                if (pressAnyText != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(animTime * 2.2f);
                    Color c = pressAnyText.color;
                    c.a = Mathf.Lerp(0.40f, 1.0f, pulse);
                    pressAnyText.color = c;
                }

                if (idleTimer >= StartupInputGraceSec && WasAnyContinueInputPressed())
                {
                    StartTransition();
                }
            }
        }

        private void UpdateAsepriteAnimations(float dt)
        {
            int frameIdx = Mathf.FloorToInt(animTime / AsepriteFrameDuration) % AsepriteFrameCount;
            if (frameIdx != lastFrameIdx)
            {
                lastFrameIdx = frameIdx;
                if (decorRenderer != null && decorFrames != null && decorFrames[frameIdx] != null)
                {
                    decorRenderer.sprite = decorFrames[frameIdx];
                }
                if (cloudsRenderer != null && cloudFrames != null && cloudFrames[frameIdx] != null)
                {
                    cloudsRenderer.sprite = cloudFrames[frameIdx];
                }
                if (titleLogoImage != null && logoFrames != null && logoFrames[frameIdx] != null)
                {
                    titleLogoImage.sprite = logoFrames[frameIdx];
                }
            }

            // Gentle horizontal parallax cloud drift (subtle sway keeps full canvas covered seamlessly)
            if (cloudsRenderer != null)
            {
                cloudDriftOffset = Mathf.Sin(animTime * CloudHorizontalDriftSpeed) * 0.45f;
                Vector3 basePos = cloudsRenderer.transform.localPosition;
                cloudsRenderer.transform.localPosition = new Vector3(cloudsBaseLocalPos.x + cloudDriftOffset, basePos.y, basePos.z);
            }
        }

        private static bool WasAnyContinueInputPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            var mouse = Mouse.current;
            if (mouse != null &&
                (mouse.leftButton.wasPressedThisFrame ||
                 mouse.rightButton.wasPressedThisFrame ||
                 mouse.middleButton.wasPressedThisFrame))
            {
                return true;
            }

            var pad = Gamepad.current;
            if (pad != null &&
                (pad.buttonSouth.wasPressedThisFrame ||
                 pad.buttonEast.wasPressedThisFrame ||
                 pad.buttonWest.wasPressedThisFrame ||
                 pad.buttonNorth.wasPressedThisFrame ||
                 pad.startButton.wasPressedThisFrame ||
                 pad.selectButton.wasPressedThisFrame ||
                 pad.leftShoulder.wasPressedThisFrame ||
                 pad.rightShoulder.wasPressedThisFrame ||
                 pad.leftTrigger.wasPressedThisFrame ||
                 pad.rightTrigger.wasPressedThisFrame ||
                 pad.dpad.up.wasPressedThisFrame ||
                 pad.dpad.down.wasPressedThisFrame ||
                 pad.dpad.left.wasPressedThisFrame ||
                 pad.dpad.right.wasPressedThisFrame ||
                 pad.leftStickButton.wasPressedThisFrame ||
                 pad.rightStickButton.wasPressedThisFrame))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Triggers the one-shot cinematic sky-to-city camera descent. Safe to call programmatically for testing.
        /// Ignored if already transitioning or completed.
        /// </summary>
        public void TriggerTransition()
        {
            if (CurrentState == TitleScreenState.TitleScreenIdle)
            {
                StartTransition();
            }
        }

        private void StartTransition()
        {
            CurrentState = TitleScreenState.TransitionPlaying;
            UIClickAudioSystem.PlayGlobalClick();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CinematicDescentRoutine());
        }

        private IEnumerator CinematicDescentRoutine()
        {
            float elapsed = 0f;
            Vector2 logoStartPos = titleLogoRect != null ? titleLogoRect.anchoredPosition : Vector2.zero;
            Vector2 promptStartPos = pressAnyText != null ? pressAnyText.rectTransform.anchoredPosition : Vector2.zero;

            // Phases 2 & 3: Fade out prompt/logo while Orthographic Camera descends smoothly from sky to city
            while (elapsed < CameraDescentSec)
            {
                elapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(elapsed / CameraDescentSec);

                // Phase 2: Quick smooth fade-out of Title overlay & slight upward drift
                if (titleOverlayGroup != null)
                {
                    float fadeT = Mathf.Clamp01(elapsed / PromptFadeOutSec);
                    float easedFade = fadeT * fadeT;
                    titleOverlayGroup.alpha = 1f - easedFade;
                    if (titleLogoRect != null)
                    {
                        titleLogoRect.anchoredPosition = logoStartPos + new Vector2(0f, 24f * fadeT);
                    }
                    if (pressAnyText != null)
                    {
                        pressAnyText.rectTransform.anchoredPosition = promptStartPos + new Vector2(0f, 14f * fadeT);
                    }
                    if (fadeT >= 1f && titleOverlayGo.activeSelf)
                    {
                        titleOverlayGo.SetActive(false);
                    }
                }

                // Cubic ease-in-out for natural aerial descent
                float easedCam = rawT < 0.5f
                    ? 4f * rawT * rawT * rawT
                    : 1f - Mathf.Pow(-2f * rawT + 2f, 3f) * 0.5f;

                Vector3 camPos = Vector3.Lerp(skyCamPos, cityCamPos, easedCam);
                float ortho = Mathf.Lerp(skyOrthoSize, cityOrthoSize, easedCam);
                ApplyCameraState(camPos, ortho);

                // Multi-layer vertical parallax relative to descent distance
                float descentDelta = skyCamPos.y - camPos.y;
                if (skyBgRenderer != null)
                {
                    skyBgRenderer.transform.localPosition = skyBgBaseLocalPos + new Vector3(0f, -descentDelta * 0.14f, 0f);
                    float bgFade = 1f - Mathf.Clamp01((rawT - 0.45f) / 0.45f);
                    SetRendererAlpha(skyBgRenderer, bgFade);
                }
                if (skySeamRenderer != null)
                {
                    skySeamRenderer.transform.localPosition = skySeamBaseLocalPos + new Vector3(0f, -descentDelta * 0.14f, 0f);
                    float seamFade = 1f - Mathf.Clamp01((rawT - 0.45f) / 0.45f);
                    SetRendererAlpha(skySeamRenderer, seamFade);
                }
                if (decorRenderer != null)
                {
                    decorRenderer.transform.localPosition = decorBaseLocalPos + new Vector3(0f, -descentDelta * 0.20f, 0f);
                    float decorFade = 1f - Mathf.Clamp01((rawT - 0.20f) / 0.45f);
                    SetRendererAlpha(decorRenderer, decorFade);
                }
                if (cloudsRenderer != null)
                {
                    cloudsRenderer.transform.localPosition = cloudsBaseLocalPos + new Vector3(cloudDriftOffset, -descentDelta * 0.34f, 0f);
                    float cloudFade = 1f - Mathf.Clamp01((rawT - 0.42f) / 0.45f);
                    SetRendererAlpha(cloudsRenderer, cloudFade);
                }
                if (distantCityRenderer != null)
                {
                    distantCityRenderer.transform.localPosition = distantCityBaseLocalPos + new Vector3(0f, -descentDelta * 0.22f, 0f);
                    float distFade = 1f - Mathf.Clamp01((rawT - 0.35f) / 0.42f);
                    SetRendererAlpha(distantCityRenderer, distFade);
                }

                yield return null;
            }

            // Lock camera cleanly at exact Main Menu city coordinates
            ApplyCameraState(cityCamPos, cityOrthoSize);
            if (titleOverlayGo != null) titleOverlayGo.SetActive(false);
            if (skyBackdropRoot != null) skyBackdropRoot.SetActive(false);

            // Phase 4: Smooth fade-in of Main Menu UI (buttons remain non-interactable until fade completes)
            float menuElapsed = 0f;
            while (menuElapsed < MenuFadeInSec)
            {
                menuElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(menuElapsed / MenuFadeInSec);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                SetMainMenuGroupsVisible(eased, false);
                yield return null;
            }

            SetMainMenuGroupsVisible(1f, true);
            s_hasCompletedTitleIntroThisSession = true;
            CurrentState = TitleScreenState.MainMenuActive;
            LootopiaInputManager.Instance?.SuppressGameplayInputBriefly(0.15f);
            transitionRoutine = null;

            OnMainMenuRevealed?.Invoke();
        }

        private static void SetRendererAlpha(SpriteRenderer sr, float alpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = Mathf.Clamp01(alpha);
            sr.color = c;
        }

        private void OnDestroy()
        {
            if (skyBackdropRoot != null)
            {
                Destroy(skyBackdropRoot);
                skyBackdropRoot = null;
            }

            for (int i = 0; i < runtimeSprites.Count; i++)
            {
                if (runtimeSprites[i] != null)
                {
                    Destroy(runtimeSprites[i]);
                }
            }
            runtimeSprites.Clear();
        }
    }
}

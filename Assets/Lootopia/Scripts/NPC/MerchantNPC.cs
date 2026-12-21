using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lootopia
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class MerchantNPC : MonoBehaviour
    {
        [SerializeField] private float interactRange = 3.2f;
        [SerializeField] private Sprite[] idleFrames;

        public static bool IsAnyPlayerInInteractRange { get; private set; }
        public static int LastInteractConsumedFrame { get; private set; } = -1;

        public bool PlayerInRange { get; private set; }

        private SpriteRenderer sr;
        private Transform playerTransform;
        private InputAction interactAction;
        private GameObject promptObj;
        private TextMeshPro promptTmp;
        private float animTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsAnyPlayerInInteractRange = false;
            LastInteractConsumedFrame = -1;
        }

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            BuildWorldPrompt();
            RefreshPromptText();
        }

        private void OnEnable()
        {
            LootopiaInputManager.OnBindingsChanged += HandleInputConfigChanged;
            LootopiaInputManager.OnActiveDeviceChanged += HandleDeviceChanged;
            LootopiaLocalization.OnLanguageChanged += HandleLanguageChanged;
            RebuildInteractAction();
            RefreshPromptText();
        }

        private void OnDisable()
        {
            LootopiaInputManager.OnBindingsChanged -= HandleInputConfigChanged;
            LootopiaInputManager.OnActiveDeviceChanged -= HandleDeviceChanged;
            LootopiaLocalization.OnLanguageChanged -= HandleLanguageChanged;
            if (PlayerInRange) IsAnyPlayerInInteractRange = false;
            PlayerInRange = false;
            DisposeInteractAction();
        }

        private void HandleInputConfigChanged()
        {
            RebuildInteractAction();
            RefreshPromptText();
        }

        private void HandleDeviceChanged(InputDeviceFamily _) => RefreshPromptText();
        private void HandleLanguageChanged(GameLanguage _) => RefreshPromptText();

        private void RebuildInteractAction()
        {
            DisposeInteractAction();
            interactAction = new InputAction("Interact", InputActionType.Button);
            interactAction.AddBinding("<Keyboard>/e");
            interactAction.AddBinding(LootopiaInputManager.StaticGetBindingPath(RebindableGamepadAction.Attack));
            interactAction.Enable();
        }

        private void DisposeInteractAction()
        {
            interactAction?.Disable();
            interactAction?.Dispose();
            interactAction = null;
        }

        public void RefreshPromptText()
        {
            if (promptTmp == null) return;
            var mgr = LootopiaInputManager.Instance;
            bool pad = mgr != null && mgr.IsUsingController;
            string keyLabel = pad
                ? ControllerPromptIcons.GetActionLabel(RebindableGamepadAction.Attack)
                : "E";
            string merchName = LootopiaLocalization.Get("hud_btn_merchant");
            promptTmp.text = $"[{keyLabel}] {merchName}";
        }

        private void Update()
        {
            if (idleFrames != null && idleFrames.Length > 0 && sr != null)
            {
                animTimer += Time.deltaTime;
                int idx = Mathf.FloorToInt(animTimer * 2.5f) % idleFrames.Length;
                if (idleFrames[idx] != null) sr.sprite = idleFrames[idx];
            }

            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<PlayerController2D>();
                if (p != null) playerTransform = p.transform;
            }

            if (playerTransform == null) return;

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            var gsm = GameStateManager.Instance;
            var ui = gsm != null ? gsm.UIState : null;
            bool canInteract = gsm == null || (gsm.CurrentState == GameState.Playing && !gsm.IsTransitioningToBoss);
            PlayerInRange = canInteract && dist <= interactRange;
            IsAnyPlayerInInteractRange = PlayerInRange && (ui == null || !ui.IsGameplayInputBlocked);

            if (promptObj != null)
            {
                promptObj.SetActive(IsAnyPlayerInInteractRange);
            }

            if (LootopiaInputManager.Instance != null && LootopiaInputManager.Instance.IsGameplayInputSuppressed)
            {
                return;
            }

            if (PlayerInRange && interactAction != null && interactAction.WasPressedThisFrame())
            {
                if (ui != null && gsm != null && gsm.CurrentState == GameState.Playing && !gsm.IsTransitioningToBoss)
                {
                    LastInteractConsumedFrame = Time.frameCount;
                    LootopiaInputManager.Instance?.SuppressGameplayInputBriefly(0.14f);
                    gsm.Sfx?.Play(SfxType.UiClick);
                    if (ui.ActivePanel == UIPanelType.Dialogue || ui.ActivePanel == UIPanelType.Merchant)
                    {
                        ui.CloseAll();
                    }
                    else
                    {
                        ui.OpenPanel(UIPanelType.Dialogue);
                    }
                }
            }
        }

        private void BuildWorldPrompt()
        {
            promptObj = new GameObject("InteractPrompt");
            promptObj.transform.SetParent(transform, false);
            promptObj.transform.localPosition = new Vector3(0f, 2.65f, 0f);

            promptTmp = promptObj.AddComponent<TextMeshPro>();
            promptTmp.text = "[E] Merchant";
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = new Color(0.72f, 1f, 0.94f, 1f);
            LootopiaTypography.ApplyStyle(promptTmp, LootopiaTextStyle.WorldPrompt, 4.0f);

            var rt = promptTmp.rectTransform;
            rt.sizeDelta = new Vector2(4.5f, 1.0f);

            var mr = promptObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = "Characters";
                mr.sortingOrder = 15;
            }
            promptObj.SetActive(false);
        }
    }
}

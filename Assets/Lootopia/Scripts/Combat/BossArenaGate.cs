using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lootopia
{
    /// <summary>
    /// Physical gate and interaction controller at the Boss Arena entrance.
    /// Blocks entry until the player purchases the one-time Boss Arena Key, then stays permanently open.
    /// </summary>
    public class BossArenaGate : MonoBehaviour
    {
        [SerializeField] private float interactRange = 3.2f;

        public static bool IsPlayerAtLockedGate { get; private set; }
        public static int LastGateInteractFrame { get; private set; } = -1;

        private BoxCollider2D barrierCol;
        private GameObject promptObj;
        private TextMeshPro promptTmp;
        private Transform playerTransform;
        private InputAction interactAction;
        private float lastBumpNotifyTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPlayerAtLockedGate = false;
            LastGateInteractFrame = -1;
        }

        private void Awake()
        {
            EnsureBarrierCollider();
            BuildWorldPrompt();
            RefreshGateState();
        }

        private void OnEnable()
        {
            interactAction = new InputAction("BossGateInteract", InputActionType.Button);
            interactAction.AddBinding("<Keyboard>/e");
            interactAction.AddBinding("<Gamepad>/buttonWest");
            interactAction.Enable();

            LootopiaLocalization.OnLanguageChanged += HandleLanguageChanged;
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnProgressionChanged += RefreshGateState;
            }
            RefreshGateState();
        }

        private void OnDisable()
        {
            interactAction?.Disable();
            interactAction?.Dispose();
            interactAction = null;

            LootopiaLocalization.OnLanguageChanged -= HandleLanguageChanged;
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnProgressionChanged -= RefreshGateState;
            }
            IsPlayerAtLockedGate = false;
        }

        private void HandleLanguageChanged(GameLanguage _) => RefreshPromptText();

        private void EnsureBarrierCollider()
        {
            var existing = transform.Find("BossGateBarrier");
            GameObject barrierGo = existing != null ? existing.gameObject : new GameObject("BossGateBarrier");
            barrierGo.transform.SetParent(transform, false);
            barrierGo.transform.localPosition = new Vector3(-0.9f, 4.0f, 0f);

            barrierCol = barrierGo.GetComponent<BoxCollider2D>();
            if (barrierCol == null) barrierCol = barrierGo.AddComponent<BoxCollider2D>();
            barrierCol.size = new Vector2(0.8f, 12.0f);
            barrierCol.isTrigger = false;
        }

        private void BuildWorldPrompt()
        {
            var existing = transform.Find("GatePrompt");
            if (existing != null) Destroy(existing.gameObject);

            promptObj = new GameObject("GatePrompt");
            promptObj.transform.SetParent(transform, false);
            promptObj.transform.localPosition = new Vector3(-1.2f, 2.8f, 0f);

            promptTmp = promptObj.AddComponent<TextMeshPro>();
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = new Color(1f, 0.92f, 0.56f, 1f);
            LootopiaTypography.ApplyStyle(promptTmp, LootopiaTextStyle.WorldPrompt, 4.0f);
            promptTmp.rectTransform.sizeDelta = new Vector2(6.5f, 1.2f);

            var mr = promptObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = "Characters";
                mr.sortingOrder = 15;
            }
            RefreshPromptText();
            promptObj.SetActive(false);
        }

        private void RefreshPromptText()
        {
            if (promptTmp == null) return;
            var gsm = GameStateManager.Instance;
            bool hasKey = gsm != null && gsm.HasDragonsealKey;
            promptTmp.text = hasKey
                ? LootopiaLocalization.Get("boss_gate_prompt_use_key")
                : LootopiaLocalization.Format("boss_gate_prompt_need_key", LootopiaRules.BossSealCostLumen);
            promptTmp.color = hasKey
                ? new Color(0.55f, 1f, 0.78f, 1f)
                : new Color(1f, 0.92f, 0.56f, 1f);
        }

        public void RefreshGateState()
        {
            var gsm = GameStateManager.Instance;
            bool unlocked = gsm != null && gsm.BossArenaUnlocked;
            if (barrierCol != null) barrierCol.enabled = !unlocked;
            if (unlocked)
            {
                IsPlayerAtLockedGate = false;
                if (promptObj != null) promptObj.SetActive(false);
            }
        }

        private void Update()
        {
            var gsm = GameStateManager.Instance;
            bool unlocked = gsm != null && gsm.BossArenaUnlocked;
            if (barrierCol != null && barrierCol.enabled == unlocked)
            {
                barrierCol.enabled = !unlocked;
            }
            if (unlocked)
            {
                IsPlayerAtLockedGate = false;
                if (promptObj != null && promptObj.activeSelf) promptObj.SetActive(false);
                return;
            }

            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<PlayerController2D>();
                if (p != null) playerTransform = p.transform;
            }
            if (playerTransform == null) return;

            float dist = Mathf.Abs(playerTransform.position.x - transform.position.x);
            var ui = gsm != null ? gsm.UIState : null;
            bool canPrompt = gsm != null && gsm.CurrentState == GameState.Playing && (ui == null || !ui.IsGameplayInputBlocked);
            bool inRange = canPrompt && dist <= interactRange && playerTransform.position.x < transform.position.x;

            IsPlayerAtLockedGate = inRange;
            if (promptObj != null && promptObj.activeSelf != inRange)
            {
                promptObj.SetActive(inRange);
                if (inRange) RefreshPromptText();
            }

            // Gentle reminder if player bumps right up against locked gate
            if (inRange && dist <= 1.55f && Time.unscaledTime - lastBumpNotifyTime > 3.5f)
            {
                lastBumpNotifyTime = Time.unscaledTime;
                if (gsm != null && gsm.HasDragonsealKey)
                {
                    gsm.UIState?.Notify(LootopiaLocalization.Get("boss_gate_has_key_hint"));
                }
                else
                {
                    gsm?.UIState?.Notify(LootopiaLocalization.Format("boss_gate_need_key", LootopiaRules.BossSealCostLumen));
                }
            }

            if (inRange && interactAction != null && interactAction.WasPressedThisFrame())
            {
                LastGateInteractFrame = Time.frameCount;
                LootopiaInputManager.Instance?.SuppressGameplayInputBriefly(0.14f);
                gsm?.Sfx?.Play(SfxType.UiClick);
                if (gsm != null && gsm.HasDragonsealKey)
                {
                    if (gsm.TryUnlockBossArenaWithKey(out _))
                    {
                        RefreshGateState();
                    }
                }
                else
                {
                    gsm?.UIState?.Notify(LootopiaLocalization.Format("boss_gate_need_key", LootopiaRules.BossSealCostLumen), true);
                }
            }
        }
    }
}

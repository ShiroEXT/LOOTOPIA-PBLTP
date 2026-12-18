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

        public bool PlayerInRange { get; private set; }

        private SpriteRenderer sr;
        private Transform playerTransform;
        private InputAction interactAction;
        private GameObject promptObj;
        private float animTimer;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            BuildWorldPrompt();
        }

        private void OnEnable()
        {
            interactAction = new InputAction("Interact", InputActionType.Button);
            interactAction.AddBinding("<Keyboard>/e");
            interactAction.AddBinding("<Gamepad>/buttonNorth");
            interactAction.Enable();
        }

        private void OnDisable()
        {
            interactAction?.Disable();
            interactAction?.Dispose();
            interactAction = null;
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
            bool canInteract = gsm == null || gsm.CurrentState == GameState.Playing;
            PlayerInRange = canInteract && dist <= interactRange;

            if (promptObj != null)
            {
                promptObj.SetActive(PlayerInRange && (ui == null || !ui.IsGameplayInputBlocked));
            }

            if (PlayerInRange && interactAction != null && interactAction.WasPressedThisFrame())
            {
                if (ui != null && gsm != null && gsm.CurrentState == GameState.Playing)
                {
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

            var tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "[E] Merchant";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.72f, 1f, 0.94f, 1f);
            LootopiaTypography.ApplyStyle(tmp, LootopiaTextStyle.WorldPrompt, 4.0f);

            var rt = tmp.rectTransform;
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

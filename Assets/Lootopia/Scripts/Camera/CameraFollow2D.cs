using UnityEngine;

namespace Lootopia
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Dungeon Slasher Side-View Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float deadZoneX = 1.1f;
        [SerializeField] private float lookAhead = 2.4f;
        [SerializeField] private float lookAheadSpeed = 4.5f;
        [SerializeField] private bool lockVerticalToGround = true;
        [SerializeField] private float fixedCameraY = 3.85f;
        [SerializeField] private float baseOrthoSize = 5.0f;
        [SerializeField] private float bossMaxOrthoSize = 6.2f;
        [SerializeField] private float bossEngageRange = 13.5f;
        [SerializeField] private float zoomSmoothTime = 0.35f;

        [Header("World Bounds")]
        [SerializeField] private float minX = 0f;
        [SerializeField] private float maxX = 160f;
        [SerializeField] private float minY = -2.5f;
        [SerializeField] private float maxY = 14f;

        public float MinX => minX;
        public float MaxX => maxX;
        public float MinY => minY;
        public float MaxY => maxY;
        public float BaseOrthoSize => baseOrthoSize;
        public float DeadZoneX => deadZoneX;
        public float LookAhead => lookAhead;
        public bool IsBossFramingActive { get; private set; }
        public bool IsShaking => shakeTimer > 0f;

        private UnityEngine.Camera cam;
        private PlayerController2D playerController;
        private EnemyController2D activeBoss;
        private Vector3 basePosition;
        private Vector3 velocity;
        private float currentLookAhead;
        private float deadZoneAnchorX;
        private float zoomVelocity;
        private float bossScanTimer;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        private void Awake()
        {
            cam = GetComponent<UnityEngine.Camera>();
            if (cam != null && baseOrthoSize > 0.5f)
            {
                cam.orthographicSize = baseOrthoSize;
            }
            basePosition = transform.position;
            if (target != null) deadZoneAnchorX = target.position.x;
        }

        private void OnEnable()
        {
            BindPlayerEvent();
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.Respawned -= SnapToTarget;
            }
        }

        private void Start()
        {
            BindPlayerEvent();
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (playerController == null) BindPlayerEvent();

            // Periodically locate the nearest alive Boss for dynamic side-view Boss framing
            bossScanTimer -= Time.deltaTime;
            if (bossScanTimer <= 0f)
            {
                bossScanTimer = 0.25f;
                activeBoss = FindNearestAliveBoss();
            }

            float targetX = target.position.x;
            if (Mathf.Abs(targetX - deadZoneAnchorX) > deadZoneX)
            {
                deadZoneAnchorX = targetX - Mathf.Sign(targetX - deadZoneAnchorX) * deadZoneX;
            }

            float targetLook = playerController != null
                ? (playerController.FacingRight ? lookAhead : -lookAhead)
                : 0f;
            currentLookAhead = Mathf.Lerp(currentLookAhead, targetLook, Time.deltaTime * lookAheadSpeed);

            float focusX = deadZoneAnchorX + offset.x + currentLookAhead;
            float targetOrtho = baseOrthoSize;
            IsBossFramingActive = false;

            if (activeBoss != null && !activeBoss.IsDead)
            {
                float dist = Mathf.Abs(activeBoss.transform.position.x - targetX);
                if (dist <= bossEngageRange)
                {
                    IsBossFramingActive = true;
                    // Blend focus gently toward midpoint so both Julian and Boss remain framed clearly
                    float midX = (targetX + activeBoss.transform.position.x) * 0.5f;
                    focusX = Mathf.Lerp(focusX, midX, 0.72f);

                    float aspect = cam != null ? Mathf.Max(1.2f, cam.aspect) : (16f / 9f);
                    float neededHalfW = (dist * 0.5f) + 3.4f;
                    float neededOrtho = neededHalfW / aspect;
                    targetOrtho = Mathf.Clamp(Mathf.Max(baseOrthoSize, neededOrtho), baseOrthoSize, bossMaxOrthoSize);
                }
            }

            if (cam != null)
            {
                cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetOrtho, ref zoomVelocity, zoomSmoothTime);
            }

            float desiredY = lockVerticalToGround ? fixedCameraY : target.position.y + offset.y;
            if (IsBossFramingActive && cam != null)
            {
                // Lift camera slightly during zoom-out so the road stays grounded cleanly in the lower third
                desiredY += (cam.orthographicSize - baseOrthoSize) * 0.55f;
            }

            Vector3 desired = new Vector3(focusX, desiredY, transform.position.z);
            desired = ClampToBounds(desired);
            Vector3 smoothed = Vector3.SmoothDamp(basePosition, desired, ref velocity, smoothTime);
            smoothed.z = transform.position.z;
            basePosition = ClampToBounds(smoothed);

            Vector3 shakeOffset = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);
                float damper = shakeDuration > 0.001f ? (shakeTimer / shakeDuration) : 0f;
                float mag = shakeIntensity * damper;
                shakeOffset = new Vector3(
                    Mathf.Sin(Time.unscaledTime * 68f) * mag,
                    Mathf.Cos(Time.unscaledTime * 54f) * mag * 0.75f,
                    0f);
            }

            transform.position = basePosition + shakeOffset;
        }

        private EnemyController2D FindNearestAliveBoss()
        {
            if (target == null) return null;
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
            EnemyController2D best = null;
            float bestDist = float.PositiveInfinity;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || !e.IsBoss || e.IsDead) continue;
                float d = Mathf.Abs(e.transform.position.x - target.position.x);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }
            return best;
        }

        public void TriggerShake(float intensity = 0.16f, float duration = 0.18f)
        {
            if (intensity <= 0f || duration <= 0f) return;
            shakeIntensity = Mathf.Max(shakeIntensity * (shakeTimer > 0f ? 1f : 0f), intensity);
            shakeDuration = Mathf.Max(0.01f, duration);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        public void SetTarget(Transform newTarget)
        {
            if (playerController != null)
            {
                playerController.Respawned -= SnapToTarget;
                playerController = null;
            }
            target = newTarget;
            BindPlayerEvent();
        }

        public void SetBounds(float newMinX, float newMaxX, float newMinY, float newMaxY)
        {
            minX = newMinX;
            maxX = newMaxX;
            minY = newMinY;
            maxY = newMaxY;
        }

        public void SetBossArenaBounds(float arenaMinX, float arenaMaxX)
        {
            minX = arenaMinX;
            maxX = arenaMaxX;
        }

        public void ResetWorldBounds()
        {
            minX = 0f;
            maxX = 160f;
            minY = -2.5f;
            maxY = 14f;
        }

        public void SnapToBossArena(Vector3 playerPos, Vector3 bossPos)
        {
            if (cam == null) cam = GetComponent<UnityEngine.Camera>();
            float dist = Mathf.Abs(bossPos.x - playerPos.x);
            float midX = (playerPos.x + bossPos.x) * 0.5f;
            if (cam != null)
            {
                float aspect = Mathf.Max(1.2f, cam.aspect);
                float neededOrtho = Mathf.Clamp(Mathf.Max(baseOrthoSize, ((dist * 0.5f) + 3.4f) / aspect), baseOrthoSize, bossMaxOrthoSize);
                cam.orthographicSize = neededOrtho;
            }
            deadZoneAnchorX = playerPos.x;
            currentLookAhead = playerPos.x <= bossPos.x ? lookAhead : -lookAhead;
            IsBossFramingActive = true;
            zoomVelocity = 0f;
            float desiredY = lockVerticalToGround ? fixedCameraY : playerPos.y + offset.y;
            if (cam != null) desiredY += (cam.orthographicSize - baseOrthoSize) * 0.55f;
            Vector3 desired = ClampToBounds(new Vector3(midX, desiredY, transform.position.z));
            basePosition = desired;
            transform.position = desired;
            velocity = Vector3.zero;
            shakeTimer = 0f;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            if (cam == null) cam = GetComponent<UnityEngine.Camera>();
            if (cam != null && baseOrthoSize > 0.5f)
            {
                cam.orthographicSize = baseOrthoSize;
            }
            deadZoneAnchorX = target.position.x;
            zoomVelocity = 0f;
            IsBossFramingActive = false;

            float targetLook = playerController != null
                ? (playerController.FacingRight ? lookAhead : -lookAhead)
                : lookAhead;
            currentLookAhead = targetLook;

            float desiredY = lockVerticalToGround ? fixedCameraY : target.position.y + offset.y;
            Vector3 desired = new Vector3(
                deadZoneAnchorX + offset.x + currentLookAhead,
                desiredY,
                transform.position.z
            );
            basePosition = ClampToBounds(desired);
            transform.position = basePosition;
            velocity = Vector3.zero;
            shakeTimer = 0f;
        }

        public Vector3 GetClampedDesiredPosition()
        {
            if (target == null) return transform.position;
            float focusX = deadZoneAnchorX + offset.x + currentLookAhead;
            float desiredY = lockVerticalToGround ? fixedCameraY : target.position.y + offset.y;
            if (IsBossFramingActive && activeBoss != null && !activeBoss.IsDead)
            {
                float midX = (target.position.x + activeBoss.transform.position.x) * 0.5f;
                focusX = Mathf.Lerp(focusX, midX, 0.72f);
                if (cam != null) desiredY += (cam.orthographicSize - baseOrthoSize) * 0.55f;
            }
            Vector3 desired = new Vector3(focusX, desiredY, transform.position.z);
            return ClampToBounds(desired);
        }

        private Vector3 ClampToBounds(Vector3 pos)
        {
            if (cam == null) return pos;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;

            float lowX = minX + halfW;
            float highX = maxX - halfW;
            pos.x = lowX > highX ? (minX + maxX) * 0.5f : Mathf.Clamp(pos.x, lowX, highX);

            float lowY = minY + halfH;
            float highY = maxY - halfH;
            pos.y = lowY > highY ? (minY + maxY) * 0.5f : Mathf.Clamp(pos.y, lowY, highY);

            return pos;
        }

        private void BindPlayerEvent()
        {
            if (target == null) return;
            var ctrl = target.GetComponent<PlayerController2D>();
            if (ctrl != null && ctrl != playerController)
            {
                if (playerController != null)
                {
                    playerController.Respawned -= SnapToTarget;
                }
                playerController = ctrl;
                playerController.Respawned += SnapToTarget;
            }
        }
    }
}

using UnityEngine;

namespace Lootopia
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerController2D controller;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite jumpSprite;
        [SerializeField] private Sprite fallSprite;
        [SerializeField] private float idleFps = 3f;
        [SerializeField] private float runFps = 10f;

        private SpriteRenderer sr;
        private float timer;
        private int lastState = -1;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (controller == null)
            {
                controller = GetComponent<PlayerController2D>();
            }
        }

        private void LateUpdate()
        {
            if (controller == null || sr == null) return;

            Vector2 vel = controller.Velocity;
            int state;
            if (!controller.IsGrounded)
            {
                state = vel.y > 0.05f ? 2 : 3;
            }
            else if (Mathf.Abs(vel.x) > 0.1f)
            {
                state = 1;
            }
            else
            {
                state = 0;
            }

            if (state != lastState)
            {
                timer = 0f;
                lastState = state;
            }
            else
            {
                timer += Time.deltaTime;
            }

            switch (state)
            {
                case 0:
                    ApplyFrames(idleFrames, idleFps);
                    break;
                case 1:
                    ApplyFrames(runFrames, runFps);
                    break;
                case 2:
                    if (jumpSprite != null) sr.sprite = jumpSprite;
                    break;
                case 3:
                    if (fallSprite != null) sr.sprite = fallSprite;
                    break;
            }
        }

        private void ApplyFrames(Sprite[] frames, float fps)
        {
            if (frames == null || frames.Length == 0) return;
            int idx = Mathf.FloorToInt(timer * Mathf.Max(0.1f, fps)) % frames.Length;
            if (frames[idx] != null)
            {
                sr.sprite = frames[idx];
            }
        }
    }
}

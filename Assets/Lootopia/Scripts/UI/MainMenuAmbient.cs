using System.Collections.Generic;
using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Lightweight ambient visual controller for the Main Menu city diorama:
    /// slowly drifting clouds, idle 2-frame animations for Julian & Merchant NPC,
    /// soft lamp glow pulsing, floating pastel motes, and gentle logo breathing.
    /// </summary>
    public class MainMenuAmbient : MonoBehaviour
    {
        [Header("Clouds (Parallax Drift)")]
        [SerializeField] private Transform[] clouds;
        [SerializeField] private float cloudSpeed = 0.24f;
        [SerializeField] private float cloudWrapHalfWidth = 14.5f;

        [Header("Character Idle Animations")]
        [SerializeField] private SpriteRenderer julianRenderer;
        [SerializeField] private Sprite[] julianIdleFrames;
        [SerializeField] private SpriteRenderer merchantRenderer;
        [SerializeField] private Sprite[] merchantIdleFrames;
        [SerializeField] private float idleFrameRate = 2.6f;

        [Header("Streetlamp Soft Glows")]
        [SerializeField] private SpriteRenderer[] lampGlows;

        [Header("Floating Ambient Motes")]
        [SerializeField] private Transform[] ambientMotes;

        [Header("Logo & Crystal Breathing")]
        [SerializeField] private RectTransform logoContainer;
        [SerializeField] private RectTransform[] decorativeCrystals;

        private readonly List<Vector3> moteOrigins = new List<Vector3>();
        private Vector2 logoBasePos;
        private readonly List<Vector2> crystalBasePositions = new List<Vector2>();
        private float animTime;

        private void Start()
        {
            moteOrigins.Clear();
            if (ambientMotes != null)
            {
                for (int i = 0; i < ambientMotes.Length; i++)
                {
                    moteOrigins.Add(ambientMotes[i] != null ? ambientMotes[i].localPosition : Vector3.zero);
                }
            }

            if (logoContainer != null)
            {
                logoBasePos = logoContainer.anchoredPosition;
            }

            crystalBasePositions.Clear();
            if (decorativeCrystals != null)
            {
                for (int i = 0; i < decorativeCrystals.Length; i++)
                {
                    crystalBasePositions.Add(decorativeCrystals[i] != null ? decorativeCrystals[i].anchoredPosition : Vector2.zero);
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            animTime += dt;

            // 1. Slow parallax clouds wrapping seamlessly
            if (clouds != null)
            {
                for (int i = 0; i < clouds.Length; i++)
                {
                    var c = clouds[i];
                    if (c == null) continue;
                    float speedMul = 0.72f + (i % 3) * 0.24f;
                    Vector3 p = c.localPosition;
                    p.x += cloudSpeed * speedMul * dt;
                    if (p.x > cloudWrapHalfWidth) p.x = -cloudWrapHalfWidth;
                    c.localPosition = p;
                }
            }

            // 2. Idle 2-frame animations for Julian & Merchant NPC
            int frame = Mathf.FloorToInt(animTime * idleFrameRate);
            if (julianRenderer != null && julianIdleFrames != null && julianIdleFrames.Length > 0)
            {
                Sprite s = julianIdleFrames[frame % julianIdleFrames.Length];
                if (s != null) julianRenderer.sprite = s;
            }
            if (merchantRenderer != null && merchantIdleFrames != null && merchantIdleFrames.Length > 0)
            {
                Sprite s = merchantIdleFrames[(frame + 1) % merchantIdleFrames.Length];
                if (s != null) merchantRenderer.sprite = s;
            }

            // 3. Soft warm streetlamp glow breathing
            if (lampGlows != null)
            {
                for (int i = 0; i < lampGlows.Length; i++)
                {
                    var g = lampGlows[i];
                    if (g == null) continue;
                    float pulse = 0.22f + Mathf.Sin(animTime * 2.1f + i * 1.7f) * 0.06f;
                    Color c = g.color;
                    c.a = pulse;
                    g.color = c;
                }
            }

            // 4. Gentle floating pastel city motes
            if (ambientMotes != null)
            {
                for (int i = 0; i < ambientMotes.Length && i < moteOrigins.Count; i++)
                {
                    var m = ambientMotes[i];
                    if (m == null) continue;
                    Vector3 o = moteOrigins[i];
                    float phase = animTime * (0.55f + (i % 4) * 0.14f) + i * 1.3f;
                    m.localPosition = new Vector3(
                        o.x + Mathf.Sin(phase * 0.9f) * 0.28f,
                        o.y + Mathf.Sin(phase) * 0.35f,
                        o.z);
                }
            }

            // 5. Subtle floating motion on logo & flanking Lumen crystals
            if (logoContainer != null)
            {
                logoContainer.anchoredPosition = new Vector2(
                    logoBasePos.x,
                    logoBasePos.y + Mathf.Sin(animTime * 1.55f) * 5.0f);
            }
            if (decorativeCrystals != null)
            {
                for (int i = 0; i < decorativeCrystals.Length && i < crystalBasePositions.Count; i++)
                {
                    var cr = decorativeCrystals[i];
                    if (cr == null) continue;
                    Vector2 bp = crystalBasePositions[i];
                    cr.anchoredPosition = new Vector2(
                        bp.x,
                        bp.y + Mathf.Sin(animTime * 2.4f + i * Mathf.PI) * 6.0f);
                }
            }
        }
    }
}

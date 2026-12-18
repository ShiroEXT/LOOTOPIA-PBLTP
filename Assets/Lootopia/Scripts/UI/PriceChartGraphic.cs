using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Lootopia
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class PriceChartGraphic : MaskableGraphic
    {
        private readonly List<float> data = new List<float>();
        private Color lineColor = new Color(0.32f, 0.92f, 0.85f, 1f);
        private float lineThickness = 3.5f;

        public float MinValue { get; private set; }
        public float MaxValue { get; private set; }
        public int PointCount => data.Count;

        public void SetSeries(IReadOnlyList<float> values, Color accentColor)
        {
            data.Clear();
            if (values != null)
            {
                for (int i = 0; i < values.Count; i++)
                {
                    data.Add(values[i]);
                }
            }
            lineColor = accentColor;
            ComputeRange();
            SetVerticesDirty();
        }

        private void ComputeRange()
        {
            if (data.Count == 0)
            {
                MinValue = 0f;
                MaxValue = 1f;
                return;
            }
            float min = data[0];
            float max = data[0];
            for (int i = 1; i < data.Count; i++)
            {
                if (data[i] < min) min = data[i];
                if (data[i] > max) max = data[i];
            }
            float pad = Mathf.Max(0.5f, (max - min) * 0.15f);
            MinValue = Mathf.Max(0f, min - pad);
            MaxValue = max + pad;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 1f || rect.height <= 1f) return;

            // Background grid lines (3 horizontal)
            Color gridCol = new Color(1f, 1f, 1f, 0.12f);
            for (int g = 0; g <= 2; g++)
            {
                float gy = Mathf.Lerp(rect.yMin + 8f, rect.yMax - 8f, g / 2f);
                AddLine(vh, new Vector2(rect.xMin, gy), new Vector2(rect.xMax, gy), 1.5f, gridCol);
            }

            if (data.Count < 2) return;

            float span = Mathf.Max(0.01f, MaxValue - MinValue);
            Vector2 prev = Vector2.zero;

            for (int i = 0; i < data.Count; i++)
            {
                float tx = i / (float)(data.Count - 1);
                float ty = Mathf.Clamp01((data[i] - MinValue) / span);
                Vector2 pt = new Vector2(
                    Mathf.Lerp(rect.xMin + 8f, rect.xMax - 8f, tx),
                    Mathf.Lerp(rect.yMin + 8f, rect.yMax - 8f, ty));

                if (i > 0)
                {
                    AddLine(vh, prev, pt, lineThickness, lineColor);
                }
                prev = pt;
            }

            // Highlight latest point with a crisp square dot
            AddDot(vh, prev, 6f, Color.white);
        }

        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
            int idx = vh.currentVertCount;

            vh.AddVert(a - perp, col, Vector2.zero);
            vh.AddVert(a + perp, col, Vector2.zero);
            vh.AddVert(b + perp, col, Vector2.zero);
            vh.AddVert(b - perp, col, Vector2.zero);

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddDot(VertexHelper vh, Vector2 center, float size, Color col)
        {
            float half = size * 0.5f;
            int idx = vh.currentVertCount;
            vh.AddVert(center + new Vector2(-half, -half), col, Vector2.zero);
            vh.AddVert(center + new Vector2(-half, half), col, Vector2.zero);
            vh.AddVert(center + new Vector2(half, half), col, Vector2.zero);
            vh.AddVert(center + new Vector2(half, -half), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}

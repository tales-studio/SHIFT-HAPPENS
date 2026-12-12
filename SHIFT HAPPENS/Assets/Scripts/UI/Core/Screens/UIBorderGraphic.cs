using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIBorderGraphic : MaskableGraphic
    {
        [SerializeField, Min(0f)] private float thickness = 2f;

        public float Thickness
        {
            get => thickness;
            set
            {
                float clamped = Mathf.Max(0f, value);
                if (Mathf.Approximately(thickness, clamped)) return;

                thickness = clamped;
                SetVerticesDirty();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (thickness <= 0f) return;

            Rect rect = GetPixelAdjustedRect();
            float t = thickness;
            Color32 vertColor = color;

            UIVertex vert = UIVertex.simpleVert;
            vert.color = vertColor;

            // Outer corners (0..3)
            vert.position = new Vector3(rect.xMin - t, rect.yMin - t); vh.AddVert(vert);
            vert.position = new Vector3(rect.xMin - t, rect.yMax + t); vh.AddVert(vert);
            vert.position = new Vector3(rect.xMax + t, rect.yMax + t); vh.AddVert(vert);
            vert.position = new Vector3(rect.xMax + t, rect.yMin - t); vh.AddVert(vert);

            // Inner corners (4..7)
            vert.position = new Vector3(rect.xMin, rect.yMin); vh.AddVert(vert);
            vert.position = new Vector3(rect.xMin, rect.yMax); vh.AddVert(vert);
            vert.position = new Vector3(rect.xMax, rect.yMax); vh.AddVert(vert);
            vert.position = new Vector3(rect.xMax, rect.yMin); vh.AddVert(vert);

            // Left strip
            vh.AddTriangle(0, 1, 5);
            vh.AddTriangle(5, 4, 0);

            // Top strip
            vh.AddTriangle(5, 1, 2);
            vh.AddTriangle(2, 6, 5);

            // Right strip
            vh.AddTriangle(7, 6, 2);
            vh.AddTriangle(2, 3, 7);

            // Bottom strip
            vh.AddTriangle(0, 4, 7);
            vh.AddTriangle(7, 3, 0);
        }
    }
}

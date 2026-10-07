using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    // 操作を遮らないUI矢印。経路を始点から少しずつ描画する。
    public sealed class SeekWordsTutorialArrow : MaskableGraphic
    {
        RectTransform[] targets;
        Vector2 offset;
        bool buttonMode;
        float progress;
        float shaftWidth = 2;
        float arrowLength = 7;
        float arrowWidth = 6;
        float pulse = 1;
        readonly List<Vector2> points = new List<Vector2>();

        public void ShowRoute(RectTransform[] route, Vector2 cellOffset)
        { targets = route; offset = cellOffset; buttonMode = false; progress = 0; SetVerticesDirty(); }

        public void PointAt(RectTransform target, Vector2 startOffset)
        { targets = new[] { target }; offset = startOffset; buttonMode = true; progress = 0; SetVerticesDirty(); }

        public void Animate(float fraction, Color tint, float width, float headLength, float headWidth, float opacity, float startPulse)
        {
            progress = fraction; color = tint; shaftWidth = Mathf.Max(0.1f, width);
            arrowLength = Mathf.Max(0.1f, headLength); arrowWidth = Mathf.Max(0.1f, headWidth);
            pulse = startPulse; canvasRenderer.SetAlpha(opacity); raycastTarget = false; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); points.Clear();
            if (targets == null || targets.Length == 0) return;
            foreach (RectTransform target in targets)
            {
                if (target == null) return;
                Vector2 center = rectTransform.InverseTransformPoint(target.TransformPoint(target.rect.center));
                points.Add(center + (buttonMode ? Vector2.zero : offset));
            }
            if (buttonMode)
            {
                Vector2 center = points[0];
                Vector2 startOffset = offset.sqrMagnitude > 0.001f ? offset : new Vector2(0, 32);
                points[0] = center + startOffset;
                Vector2 direction = startOffset.normalized;
                RectTransform target = targets[0];
                Vector2 right = (Vector2)rectTransform.InverseTransformPoint(target.TransformPoint(new Vector3(target.rect.xMax, target.rect.center.y, 0))) - center;
                Vector2 top = (Vector2)rectTransform.InverseTransformPoint(target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMax, 0))) - center;
                float distance = Mathf.Abs(Vector2.Dot(right, direction)) + Mathf.Abs(Vector2.Dot(top, direction)) + 3;
                points.Add(center + direction * distance);
            }
            if (points.Count < 2) return;
            AddDisc(mesh, points[0], shaftWidth * (1.5f + pulse), color);
            float total = 0;
            for (int i = 1; i < points.Count; i++) total += Vector2.Distance(points[i - 1], points[i]);
            float remaining = total * progress;
            Vector2 tip = points[0];
            Vector2 heading = Vector2.right;
            bool drewLine = false;
            for (int i = 1; i < points.Count && remaining > 0.001f; i++)
            {
                Vector2 delta = points[i] - points[i - 1];
                float length = delta.magnitude;
                if (length < 0.001f) continue;
                heading = delta / length;
                float drawn = Mathf.Min(remaining, length);
                tip = points[i - 1] + heading * drawn;
                AddLine(mesh, points[i - 1], tip, shaftWidth, color);
                remaining -= drawn; drewLine = true;
            }
            if (!drewLine) return;
            float headSize = Mathf.Min(arrowLength, total * progress);
            Vector2 normal = new Vector2(-heading.y, heading.x) * arrowWidth * 0.5f;
            int start = mesh.currentVertCount;
            AddVertex(mesh, tip, color);
            AddVertex(mesh, tip - heading * headSize + normal, color);
            AddVertex(mesh, tip - heading * headSize - normal, color);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        static void AddLine(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 direction = (b - a).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x) * width * 0.5f;
            int start = mesh.currentVertCount;
            AddVertex(mesh, a - normal, tint); AddVertex(mesh, a + normal, tint);
            AddVertex(mesh, b + normal, tint); AddVertex(mesh, b - normal, tint);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }

        static void AddDisc(VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            const int sides = 16;
            int start = mesh.currentVertCount;
            AddVertex(mesh, center, tint);
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * 2 * i / sides;
                AddVertex(mesh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint);
            }
            for (int i = 0; i < sides; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % sides);
        }

        static void AddVertex(VertexHelper mesh, Vector2 position, Color tint)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = new Vector3(position.x, position.y, 0); vertex.color = tint; mesh.AddVert(vertex);
        }
    }
}

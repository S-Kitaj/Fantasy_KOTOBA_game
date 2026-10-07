using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    // セルの間だけを同じ色でつなぐ。セルや文字に線を重ねない。
    public sealed class SeekWordsPathGraphic : MaskableGraphic
    {
        SeekWordsManager owner;
        public void Configure(SeekWordsManager manager)
        { owner = manager; raycastTarget = false; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (owner == null || owner.State == null) return;
            foreach (SeekWordsState.FoundWord word in owner.State.FoundWords)
                AddPath(mesh, word.Route, owner.FoundLineColor);
            AddPath(mesh, owner.State.SelectionRoute, owner.SelectedLineColor);
        }

        void AddPath(VertexHelper mesh, IReadOnlyList<int> path, Color tint)
        {
            for (int i = 1; i < path.Count; i++)
            {
                RectTransform from = owner.CellRect(path[i - 1]);
                RectTransform to = owner.CellRect(path[i]);
                if (from == null || to == null) continue;
                Vector2 a = rectTransform.InverseTransformPoint(from.TransformPoint(from.rect.center));
                Vector2 b = rectTransform.InverseTransformPoint(to.TransformPoint(to.rect.center));
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < 0.001f) continue;
                Vector2 direction = delta.normalized;
                Vector2 fromHalf = CellHalfSize(from, a);
                Vector2 toHalf = CellHalfSize(to, b);
                a += direction * EdgeDistance(fromHalf, direction);
                b -= direction * EdgeDistance(toHalf, direction);
                if (Vector2.Dot(b - a, direction) <= 0.001f) continue;

                float maximumWidth = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                    ? Mathf.Min(fromHalf.y, toHalf.y) * 2
                    : Mathf.Min(fromHalf.x, toHalf.x) * 2;
                float width = Mathf.Min(owner.LineWidth, maximumWidth);
                Vector2 normal = new Vector2(-direction.y, direction.x) * width * 0.5f;
                int start = mesh.currentVertCount;
                AddVertex(mesh, a - normal, tint); AddVertex(mesh, a + normal, tint);
                AddVertex(mesh, b + normal, tint); AddVertex(mesh, b - normal, tint);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }

        Vector2 CellHalfSize(RectTransform cell, Vector2 center)
        {
            Vector2 right = (Vector2)rectTransform.InverseTransformPoint(
                cell.TransformPoint(new Vector3(cell.rect.xMax, cell.rect.center.y, 0))) - center;
            Vector2 top = (Vector2)rectTransform.InverseTransformPoint(
                cell.TransformPoint(new Vector3(cell.rect.center.x, cell.rect.yMax, 0))) - center;
            return new Vector2(Mathf.Abs(right.x) + Mathf.Abs(top.x),
                Mathf.Abs(right.y) + Mathf.Abs(top.y));
        }

        static float EdgeDistance(Vector2 halfSize, Vector2 direction)
        {
            float x = Mathf.Abs(direction.x) > 0.0001f
                ? halfSize.x / Mathf.Abs(direction.x) : float.PositiveInfinity;
            float y = Mathf.Abs(direction.y) > 0.0001f
                ? halfSize.y / Mathf.Abs(direction.y) : float.PositiveInfinity;
            return Mathf.Min(x, y);
        }

        static void AddVertex(VertexHelper mesh, Vector2 position, Color tint)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = new Vector3(position.x, position.y, 0);
            vertex.color = tint;
            mesh.AddVert(vertex);
        }
    }
}

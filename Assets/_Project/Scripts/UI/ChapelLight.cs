using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 坐标以原画左下角为原点。微光和浮尘只覆盖光束，不参与射线检测。
    public sealed class ChapelLight : MaskableGraphic
    {
        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float t = Time.unscaledTime;
            float unit = rect.height / 1080f;
            var window = Rect.NormalizedToPoint(rect, new Vector2(0.738f, 0.77f));
            Glow(mesh, window, unit * 320f, 0.105f + 0.042f * Mathf.Sin(t * 0.78f), 32);

            // 固定初相位，不改变配方决议使用的随机序列。
            for (int i = 0; i < 52; i++)
            {
                float phase = Mathf.Repeat(i * 0.618f + t * (0.045f + i % 5 * 0.01f), 1f);
                float y = 0.22f + Mathf.Repeat(i * 0.387f, 0.52f) + phase * 0.07f;
                float x = 0.45f + y * 0.41f + Mathf.Repeat(i * 0.117f, 0.24f)
                          + 0.009f * Mathf.Sin(t * 0.55f + i);
                var center = Rect.NormalizedToPoint(rect, new Vector2(x, y));
                Glow(mesh, center, unit * (1.2f + i % 4 * 0.56f), 0.72f * Mathf.Sin(phase * Mathf.PI), 5);
            }
        }

        void Glow(VertexHelper mesh, Vector2 center, float radius, float alpha, int sides)
        {
            int start = mesh.currentVertCount;
            var tint = color;
            tint.a *= alpha;
            mesh.AddVert(center, tint, Vector2.zero);
            tint.a = 0f;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2f * Mathf.PI / sides);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                mesh.AddVert(center + offset, tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1 + (i + 1) % sides, start + 1 + i);
            }
        }
    }
}

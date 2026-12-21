using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 表盘位于局部 z=0，表壳向桌面延伸。使用世界画布的网格，侧壁随视角自然显露。
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WatchCase : MaskableGraphic, ICanvasRaycastFilter
    {
        public const float Depth = 58f;
        const int Segments = 128;

        public WatchCase() => useLegacyMeshGeneration = false;

        // 排除透明角落，避免取牌时误触。下方铭牌使用自身的矩形点击范围。
        public bool IsRaycastLocationValid(Vector2 point, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, point, cam, out var p))
                return false;
            p = (p - rectTransform.rect.center) / (rectTransform.rect.width * 0.5f);
            if (p.y < -1f || p.sqrMagnitude <= 1f) return true;
            return p.y > 0.94f && p.y < 1.56f && Mathf.Abs(p.x) <= 0.35f;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float r = rectTransform.rect.width * 0.5f;

            // 桌面上的两层阴影分别表现左上光源的投影和底盖的接触阴影。
            Shadow(mesh, new Vector2(29, -28), r * 1.22f, 0.66f, 0.76f);
            Shadow(mesh, Vector2.zero, r * 1.055f, 0.84f, 0.93f);
            Shadow(mesh, new Vector2(17, r + 40f), r * 0.42f, 0.30f, 0.42f);

            // 从底盖到表圈的截面。每相邻两圈形成一条连续的黄铜侧壁。
            Rim(mesh, r * 0.88f, Depth, 0.15f, false);
            Rim(mesh, r * 0.965f, Depth - 8f, 0.42f);
            Rim(mesh, r * 0.99f, Depth - 13f, 1.06f);
            Rim(mesh, r * 0.995f, Depth - 17f, 0.21f);
            Rim(mesh, r * 0.995f, Depth - 24f, 0.13f);
            Rim(mesh, r, Depth - 27f, 0.95f);
            Rim(mesh, r * 1.01f, 19f, 0.64f);
            Rim(mesh, r * 1.005f, 12f, 0.44f);
            Rim(mesh, r, 8f, 1.06f);
            Rim(mesh, r * 0.985f, 0f, 0.56f);
        }

        static void Rim(VertexHelper mesh, float radius, float z, float brightness, bool join = true)
        {
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (2f * Mathf.PI / Segments);
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                // 侧壁的暖色反光、暗面和窄高光沿圆周变化。
                float light = 0.55f - 0.29f * x + 0.23f * y;
                float highlight = Mathf.Pow(Mathf.Max(0f, -0.86f * x - 0.51f * y), 32f);
                Color brass = Color.Lerp(new Color(0.19f, 0.075f, 0.025f), new Color(1f, 0.66f, 0.29f), light);
                Color tint = (brass + new Color(0.46f, 0.42f, 0.31f) * highlight) * brightness;
                tint.a = 1f;
                mesh.AddVert(new Vector3(x * radius, y * radius, z), tint, Vector2.zero);
            }
            if (join) JoinRings(mesh);
        }

        static void Shadow(VertexHelper mesh, Vector2 center, float radius, float core, float opacity)
        {
            int start = mesh.currentVertCount;
            var shade = new Color(0.026f, 0.012f, 0.006f, opacity);
            mesh.AddVert(new Vector3(center.x, center.y, Depth), shade, Vector2.zero);
            for (int ring = 0; ring <= 4; ring++)
            {
                float t = ring / 4f;
                float width = radius * Mathf.Lerp(core, 1f, t);
                shade.a = opacity * (1f - Mathf.SmoothStep(0f, 1f, t));
                for (int i = 0; i < Segments; i++)
                {
                    float angle = i * (2f * Mathf.PI / Segments);
                    var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * width;
                    mesh.AddVert(new Vector3(p.x, p.y, Depth), shade, Vector2.zero);
                }
                if (ring > 0) JoinRings(mesh);
            }
            for (int i = 0; i < Segments; i++)
                mesh.AddTriangle(start, start + 1 + (i + 1) % Segments, start + 1 + i);
        }

        static void JoinRings(VertexHelper mesh)
        {
            int first = mesh.currentVertCount - Segments;
            for (int i = 0; i < Segments; i++)
            {
                int a = first + i, b = first + (i + 1) % Segments;
                mesh.AddTriangle(a - Segments, b - Segments, a);
                mesh.AddTriangle(a, b - Segments, b);
            }
        }
    }
}

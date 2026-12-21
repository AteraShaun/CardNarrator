using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 透明表针层，中心对准表盘轴孔。读档和游戏中都以回合数为唯一时间来源。
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PocketWatch : MaskableGraphic
    {
        [Range(0.2f, 1.2f)] public float Duration = 0.8f;
        float _hours;

        public PocketWatch() => useLegacyMeshGeneration = false;

        public void SetHour(int turn)
        {
            // 开局十点十分。每回合分针一圈，时针前进一小时。
            _hours = (turn % 12 + 9) % 12 + 1f / 6f;
            SetVerticesDirty();
        }

        public IEnumerator Advance(int turn)
        {
            SetHour(turn);
            float from = _hours;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Duration)
            {
                _hours = from + Mathf.SmoothStep(0f, 1f, t);
                SetVerticesDirty();
                yield return null;
            }
            SetHour(turn + 1);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = rectTransform.rect.width * 0.5f;
            var center = rectTransform.rect.center;
            Hand(mesh, center, 30f * _hours, radius * 0.65f, radius * 0.053f);
            Hand(mesh, center, 360f * _hours, radius * 0.91f, radius * 0.034f);
            Pin(mesh, center, radius * 0.078f, new Color32(49, 29, 14, 255));
            Pin(mesh, center, radius * 0.059f, new Color32(177, 105, 42, 255));
            Pin(mesh, center + new Vector2(-1.4f, 1.7f), radius * 0.036f, new Color32(243, 190, 104, 255));
            Pin(mesh, center + new Vector2(-2.3f, 2.8f), radius * 0.015f, new Color32(255, 245, 197, 255));
        }

        static void Hand(VertexHelper mesh, Vector2 center, float angle, float length, float width)
        {
            float rad = angle * Mathf.Deg2Rad;
            var axis = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * length;
            var side = new Vector2(-axis.y, axis.x).normalized * width;
            var shoulder = center + axis * 0.62f;
            var ink = new Color32(18, 24, 28, 255);
            int start = mesh.currentVertCount;
            mesh.AddVert(center - axis * 0.16f, ink, Vector2.zero);
            mesh.AddVert(shoulder + side, new Color32(63, 67, 66, 255), Vector2.zero);
            mesh.AddVert(center + axis, ink, Vector2.zero);
            mesh.AddVert(shoulder - side, ink, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        static void Pin(VertexHelper mesh, Vector2 center, float radius, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                mesh.AddVert(center + radius * new Vector2(Mathf.Sin(a), Mathf.Cos(a)), tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }
}

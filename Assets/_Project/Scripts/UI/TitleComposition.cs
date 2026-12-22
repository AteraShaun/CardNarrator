using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 菜单的版式与字体。存档和按钮行为仍由 MainMenuController 管理。
    [RequireComponent(typeof(RawImage))]
    public sealed class TitleComposition : BaseMeshEffect
    {
        public RectTransform Lettering;
        public RectTransform Light;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying) return;
            var serif = Font.CreateDynamicFontFromOSFont(
                new[] { "STZhongsong", "Noto Serif SC", "SimSun", "Microsoft YaHei" }, 96);
            if (serif != null)
                foreach (var text in Lettering.GetComponentsInChildren<Text>())
                    text.font = serif;
            Place();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (Application.isPlaying && isActiveAndEnabled) Place();
        }

        void Place()
        {
            var art = GetComponent<RawImage>();
            var size = art.rectTransform.rect.size;
            if (!Lettering || !Light || !art.texture || size.x <= 0 || size.y <= 0) return;

            // 窄屏保留左侧文字区和右侧人物。宽屏最多裁掉画高的 11%，
            // 多出的宽度交给左侧暗墙，保留完整的圆窗与长袍。
            float ratio = size.x * art.texture.height / (size.y * art.texture.width);
            float h = Mathf.Clamp(1f / ratio, 0.89f, 1f);
            float w = ratio * h;
            float x = (1f - w) * (w < 1f ? 0.44f : 1f);
            var uv = new Rect(x, (1f - h) * 0.55f, w, h);
            art.uvRect = uv;
            Light.anchorMin = -uv.min / uv.size;
            Light.anchorMax = (Vector2.one - uv.min) / uv.size;

            float scale = Mathf.Min(size.y / 1080f, size.x / 1810f);
            Lettering.localScale = Vector3.one * scale;
        }

        // 超宽屏只延伸原画最左侧的暗部，右侧人物和窗光保持等比。
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var art = (RawImage)graphic;
            var uv = art.uvRect;
            if (uv.xMin >= 0f) return;

            var rect = art.GetPixelAdjustedRect();
            mesh.Clear();
            void AddColumn(float x, float u)
            {
                mesh.AddVert(new Vector2(x, rect.yMin), art.color, new Vector2(u, uv.yMin));
                mesh.AddVert(new Vector2(x, rect.yMax), art.color, new Vector2(u, uv.yMax));
            }
            const float wall = 0.39f;
            AddColumn(rect.xMin, 0f);
            AddColumn(rect.xMin + rect.width * (wall - uv.xMin) / uv.width, wall);
            AddColumn(rect.xMax, 1f);
            for (int i = 0; i < 4; i += 2)
            {
                mesh.AddTriangle(i, i + 1, i + 3);
                mesh.AddTriangle(i, i + 3, i + 2);
            }
        }
    }
}

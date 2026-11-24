using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardNarrator.Editor
{
    // 程序化占位美术：直接用像素循环画几何形状（矩形/圆/椭圆/三角形/粗线），
    // 不依赖任何外部图片。生成到 Resources/Generated，将来可被真实素材整体替换。
    public static class ArtGenerator
    {
        public const string ArtDir = "Assets/_Project/Resources/Generated";

        public static void GenerateAll()
        {
            Directory.CreateDirectory(ArtDir);
            Save("table", GenerateTable());
            Save("card_frame", GenerateCardFrame());
            for (int i = 0; i < 8; i++) Save("icon_" + i, GenerateIcon(i));
            Save("notebook", GenerateNotebook());
            Save("watch", GenerateWatch());
            Save("end_revenge_death", GenerateEnding(new Color(0.16f, 0.03f, 0.03f), new Color(0.05f, 0.01f, 0.01f), new Color(0.34f, 0.06f, 0.05f)));
            Save("end_bleed_death", GenerateEnding(new Color(0.05f, 0.08f, 0.12f), new Color(0.015f, 0.025f, 0.045f), new Color(0.07f, 0.11f, 0.17f)));
            Save("end_revenge_done", GenerateEnding(new Color(0.24f, 0.17f, 0.06f), new Color(0.08f, 0.05f, 0.02f), new Color(0.42f, 0.32f, 0.12f)));
        }

        static Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color(0f, 0f, 0f, 0f);
            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
            tex.SetPixels(pixels);
            return tex;
        }

        static bool Inside(int x, int y, int w, int h) => x >= 0 && y >= 0 && x < w && y < h;

        static void FillRect(Texture2D t, int x0, int y0, int x1, int y1, Color c)
        {
            x0 = Mathf.Clamp(x0, 0, t.width);
            x1 = Mathf.Clamp(x1, 0, t.width);
            y0 = Mathf.Clamp(y0, 0, t.height);
            y1 = Mathf.Clamp(y1, 0, t.height);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    t.SetPixel(x, y, c);
        }

        static void FillCircle(Texture2D t, int cx, int cy, int r, Color c)
        {
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r2) continue;
                    int x = cx + dx, y = cy + dy;
                    if (Inside(x, y, t.width, t.height)) t.SetPixel(x, y, c);
                }
        }

        static void FillEllipse(Texture2D t, int cx, int cy, int rx, int ry, Color c)
        {
            for (int dy = -ry; dy <= ry; dy++)
                for (int dx = -rx; dx <= rx; dx++)
                {
                    float fx = dx / (float)rx, fy = dy / (float)ry;
                    if (fx * fx + fy * fy > 1f) continue;
                    int x = cx + dx, y = cy + dy;
                    if (Inside(x, y, t.width, t.height)) t.SetPixel(x, y, c);
                }
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static void FillTriangle(Texture2D t, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
            int maxX = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int minY = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
            int maxY = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
            float area = Cross(b - a, c - a);
            if (Mathf.Abs(area) < 0.0001f) return;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Cross(b - a, p - a) / area;
                    float w1 = Cross(c - b, p - b) / area;
                    float w2 = Cross(a - c, p - c) / area;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f && Inside(x, y, t.width, t.height))
                        t.SetPixel(x, y, color);
                }
        }

        static void DrawLine(Texture2D t, float x0, float y0, float x1, float y1, float thickness, Color c)
        {
            int minX = Mathf.FloorToInt(Mathf.Min(x0, x1) - thickness);
            int maxX = Mathf.CeilToInt(Mathf.Max(x0, x1) + thickness);
            int minY = Mathf.FloorToInt(Mathf.Min(y0, y1) - thickness);
            int maxY = Mathf.CeilToInt(Mathf.Max(y0, y1) + thickness);
            var a = new Vector2(x0, y0);
            var b = new Vector2(x1, y1);
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float half = thickness * 0.5f;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    if (!Inside(x, y, t.width, t.height)) continue;
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d;
                    if (len2 < 0.0001f) d = Vector2.Distance(p, a);
                    else
                    {
                        float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                        d = Vector2.Distance(p, a + ab * tt);
                    }
                    if (d <= half) t.SetPixel(x, y, c);
                }
        }

        static void AddNoise(Texture2D t, float amount)
        {
            var rnd = new System.Random(12345);
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                {
                    var c = t.GetPixel(x, y);
                    float n = (float)(rnd.NextDouble() * 2.0 - 1.0) * amount;
                    t.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), c.a));
                }
        }

        static void Vignette(Texture2D t, float strength)
        {
            float cx = t.width * 0.5f, cy = t.height * 0.5f;
            float maxD2 = cx * cx + cy * cy;
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float d2 = dx * dx + dy * dy;
                    float f = 1f - strength * (d2 / maxD2);
                    var c = t.GetPixel(x, y);
                    t.SetPixel(x, y, new Color(c.r * f, c.g * f, c.b * f, c.a));
                }
        }

        static bool InRoundedRect(int x, int y, int w, int h, int radius)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            int minX = radius, maxX = w - 1 - radius;
            int minY = radius, maxY = h - 1 - radius;
            if (x >= minX && x <= maxX) return true;
            if (y >= minY && y <= maxY) return true;
            int cx = x < minX ? minX : maxX;
            int cy = y < minY ? minY : maxY;
            int dx = x - cx, dy = y - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        static Texture2D GenerateTable()
        {
            int w = 1920, h = 1080;
            var t = NewTex(w, h);
            // 从上到下的木板渐变 + 板缝 + 噪点
            var top = new Color(0.20f, 0.13f, 0.08f);
            var bottom = new Color(0.10f, 0.07f, 0.045f);
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(top, bottom, y / (float)h);
                for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
            }
            var seam = new Color(0.07f, 0.04f, 0.025f);
            for (int y = 0; y < h; y += 108)
                for (int x = 0; x < w; x++) t.SetPixel(x, y, seam);
            AddNoise(t, 0.10f);
            // 桌面摆件：一张摊开的地图（右侧）和一本笔记本（左侧）
            int mx = w - 560, my = h - 420;
            FillRect(t, mx, my, mx + 440, my + 320, new Color(0.20f, 0.15f, 0.10f));
            FillRect(t, mx + 14, my + 14, mx + 426, my + 306, new Color(0.47f, 0.39f, 0.27f));
            var ink = new Color(0.33f, 0.26f, 0.18f);
            DrawLine(t, mx + 70, my + 70, mx + 190, my + 140, 4, ink);
            DrawLine(t, mx + 190, my + 140, mx + 100, my + 240, 4, ink);
            DrawLine(t, mx + 230, my + 80, mx + 360, my + 200, 4, ink);
            DrawLine(t, mx + 150, my + 220, mx + 320, my + 150, 4, ink);
            int nx = 130, ny = h - 460;
            FillRect(t, nx, ny, nx + 350, ny + 340, new Color(0.14f, 0.10f, 0.07f));
            FillRect(t, nx + 12, ny + 12, nx + 338, ny + 328, new Color(0.22f, 0.17f, 0.11f));
            FillRect(t, nx + 34, ny + 34, nx + 316, ny + 306, new Color(0.86f, 0.80f, 0.66f));
            for (int i = 0; i < 9; i++)
                DrawLine(t, nx + 46, ny + 64 + i * 28, nx + 304, ny + 64 + i * 28, 2, new Color(0.60f, 0.54f, 0.42f));
            // 烛光（右上角暖色光斑）
            FillCircle(t, 1690, 150, 200, new Color(0.28f, 0.17f, 0.07f));
            FillCircle(t, 1690, 150, 100, new Color(0.44f, 0.31f, 0.11f));
            FillCircle(t, 1690, 150, 40, new Color(0.90f, 0.75f, 0.32f));
            Vignette(t, 0.60f);
            t.Apply();
            return t;
        }

        static Texture2D GenerateCardFrame()
        {
            int w = 360, h = 540, radius = 28;
            var t = NewTex(w, h);
            // 圆角卡框：顶部 108px 是亮色名字条，其余是羊皮纸底色，边缘描深色
            var paper = new Color(0.82f, 0.75f, 0.58f);
            var border = new Color(0.10f, 0.075f, 0.05f);
            var strip = new Color(0.93f, 0.88f, 0.72f);
            var stripLine = new Color(0.28f, 0.21f, 0.13f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!InRoundedRect(x, y, w, h, radius)) continue;
                    bool edge = !InRoundedRect(x + 6, y + 6, w, h, radius)
                        || !InRoundedRect(x - 6, y - 6, w, h, radius)
                        || !InRoundedRect(x + 6, y - 6, w, h, radius)
                        || !InRoundedRect(x - 6, y + 6, w, h, radius);
                    var c = y < 108 ? strip : paper;
                    if (edge) c = border;
                    t.SetPixel(x, y, c);
                }
            for (int x = 0; x < w; x++) t.SetPixel(x, 108, stripLine);
            AddNoise(t, 0.04f);
            t.Apply();
            return t;
        }

        static Texture2D GenerateIcon(int id)
        {
            int s = 256;
            var t = NewTex(s, s);
            // 每张卡一个极简剪影图标，按 id 硬编码形状
            var dark = new Color(0.12f, 0.09f, 0.06f);
            var light = new Color(0.85f, 0.80f, 0.66f);
            var accent = new Color(0.55f, 0.16f, 0.12f);
            switch (id)
            {
                case 0:
                    FillRect(t, 40, 112, 216, 138, new Color(0.24f, 0.22f, 0.20f));
                    FillRect(t, 100, 92, 132, 176, dark);
                    FillRect(t, 190, 116, 212, 134, new Color(0.32f, 0.29f, 0.26f));
                    break;
                case 1:
                    FillCircle(t, 128, 188, 30, dark);
                    FillTriangle(t, new Vector2(128, 172), new Vector2(74, 66), new Vector2(182, 66), dark);
                    FillRect(t, 62, 58, 194, 82, dark);
                    break;
                case 2:
                    FillEllipse(t, 132, 150, 94, 32, new Color(0.45f, 0.40f, 0.34f));
                    FillCircle(t, 42, 150, 27, new Color(0.50f, 0.45f, 0.38f));
                    FillRect(t, 88, 178, 108, 210, new Color(0.40f, 0.35f, 0.30f));
                    DrawLine(t, 200, 118, 226, 70, 8, new Color(0.40f, 0.35f, 0.30f));
                    DrawLine(t, 226, 70, 206, 48, 8, new Color(0.40f, 0.35f, 0.30f));
                    break;
                case 3:
                    DrawLine(t, 66, 88, 190, 172, 13, accent);
                    DrawLine(t, 66, 128, 190, 212, 13, accent);
                    DrawLine(t, 66, 168, 190, 252, 13, accent);
                    DrawLine(t, 82, 72, 96, 86, 6, new Color(0.75f, 0.25f, 0.20f));
                    break;
                case 4:
                    FillCircle(t, 128, 128, 78, new Color(0.70f, 0.62f, 0.46f));
                    FillCircle(t, 128, 128, 62, new Color(0.90f, 0.86f, 0.74f));
                    FillRect(t, 106, 66, 150, 190, new Color(0.96f, 0.93f, 0.83f));
                    FillRect(t, 66, 106, 190, 150, new Color(0.96f, 0.93f, 0.83f));
                    break;
                case 5:
                    FillRect(t, 64, 64, 192, 192, light);
                    FillCircle(t, 102, 102, 12, dark);
                    FillCircle(t, 154, 102, 12, dark);
                    FillCircle(t, 128, 128, 12, dark);
                    FillCircle(t, 102, 154, 12, dark);
                    FillCircle(t, 154, 154, 12, dark);
                    break;
                case 6:
                    FillEllipse(t, 128, 128, 96, 58, light);
                    FillCircle(t, 128, 128, 32, accent);
                    FillCircle(t, 128, 128, 12, dark);
                    break;
                default:
                    FillTriangle(t, new Vector2(128, 198), new Vector2(96, 66), new Vector2(160, 66), new Color(0.72f, 0.72f, 0.76f));
                    FillRect(t, 78, 54, 178, 72, dark);
                    FillRect(t, 108, 34, 148, 58, new Color(0.34f, 0.22f, 0.14f));
                    break;
            }
            t.Apply();
            return t;
        }

        static Texture2D GenerateNotebook()
        {
            // 单页笔记本：去掉中缝黑线，避免描述文字跨缝难以辨认。
            // 布局：深色皮革封皮 + 单张米色书页 + 极淡横线底纹 + 左侧装订阴影
            int w = 800, h = 600;
            var t = NewTex(w, h);
            // 皮革封皮
            FillRect(t, 0, 0, w, h, new Color(0.18f, 0.13f, 0.09f));
            // 单张书页
            var page = new Color(0.91f, 0.87f, 0.76f);
            FillRect(t, 26, 20, w - 26, h - 20, page);
            // 左侧装订阴影（窄条，不进入文字区）
            FillRect(t, 26, 20, 48, h - 20, new Color(0.78f, 0.72f, 0.58f));
            // 极淡横线，仅作纸张底纹，不干扰文字
            var line = new Color(0.82f, 0.78f, 0.68f);
            for (int i = 0; i < 12; i++)
            {
                int y = 62 + i * 42;
                DrawLine(t, 58, y, w - 46, y, 2, line);
            }
            t.Apply();
            return t;
        }

        static Texture2D GenerateWatch()
        {
            int s = 256, cx = 128, cy = 128;
            var t = NewTex(s, s);
            FillCircle(t, cx, cy, 118, new Color(0.55f, 0.42f, 0.16f));
            FillCircle(t, cx, cy, 108, new Color(0.68f, 0.55f, 0.25f));
            FillCircle(t, cx, cy, 96, new Color(0.93f, 0.89f, 0.76f));
            var tick = new Color(0.20f, 0.15f, 0.08f);
            for (int i = 0; i < 12; i++)
            {
                float ang = i * Mathf.PI / 6f;
                var inner = new Vector2(cx + Mathf.Sin(ang) * 74, cy - Mathf.Cos(ang) * 74);
                var outer = new Vector2(cx + Mathf.Sin(ang) * 88, cy - Mathf.Cos(ang) * 88);
                DrawLine(t, inner.x, inner.y, outer.x, outer.y, 4, tick);
            }
            DrawLine(t, cx, cy, cx, cy - 58, 6, tick);
            DrawLine(t, cx, cy, cx + 40, cy + 34, 5, tick);
            FillCircle(t, cx, cy, 7, new Color(0.25f, 0.18f, 0.09f));
            FillRect(t, 110, 12, 146, 44, new Color(0.55f, 0.42f, 0.16f));
            t.Apply();
            return t;
        }

        static Texture2D GenerateEnding(Color top, Color bottom, Color glow)
        {
            int w = 1920, h = 1080;
            var t = NewTex(w, h);
            // 结局背景：竖向渐变 + 中心光晕 + 强暗角，三套配色对应两种死亡与胜利
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(top, bottom, y / (float)h);
                for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
            }
            AddNoise(t, 0.06f);
            FillEllipse(t, w / 2, h / 2, 640, 380, glow);
            Vignette(t, 0.75f);
            t.Apply();
            return t;
        }

        static void Save(string name, Texture2D tex)
        {
            string path = Path.Combine(ArtDir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}

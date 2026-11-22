using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 中文字体方案：运行时从 Windows 系统字体创建动态字体（雅黑/黑体），
    // 避免依赖 TMP 资源包；纯 PC 目标下简单可靠。
    public static class FontService
    {
        static Font _font;

        public static Font Get()
        {
            if (_font != null) return _font;
            foreach (var name in new[] { "Microsoft YaHei", "SimHei", "SimSun", "Arial" })
            {
                try
                {
                    var f = Font.CreateDynamicFontFromOSFont(name, 32);
                    if (f != null) { _font = f; return _font; }
                }
                catch { }
            }
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        public static void ApplyToScene()
        {
            var font = Get();
            foreach (var text in Object.FindObjectsOfType<Text>())
            {
                if (text.font == null || text.font.name == "LegacyRuntime")
                    text.font = font;
            }
        }
    }
}

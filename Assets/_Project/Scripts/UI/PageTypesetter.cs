using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 只测量排版，不在 CSV 原文中插入换行。先保证整篇能读完，再避开行首标点。
    static class PageTypesetter
    {
        public static void Fit(Text body, int maxSize, float pageWidth)
        {
            var rect = body.rectTransform;
            var layout = body.cachedTextGeneratorForLayout;
            var settings = body.GetGenerationSettings(rect.rect.size);
            int bestSize = 0, minSize = 1, bestBreaks = int.MaxValue;
            float bestWidth = pageWidth;
            for (int size = maxSize; size >= minSize && bestBreaks != 0; size--)
            {
                settings.fontSize = size;
                // 每次收窄约半个字，最多只让出三个字宽的边距。
                for (int step = 0; step <= 6; step++)
                {
                    float width = pageWidth - step * size * 0.5f;
                    settings.generationExtents = new Vector2(width, 0f);
                    float height = layout.GetPreferredHeight(body.text, settings) / body.pixelsPerUnit;
                    if (height > rect.rect.height - 4f) break;
                    int bad = 0;
                    foreach (var line in layout.lines)
                    {
                        int start = line.startCharIdx;
                        if (start <= 0 || start >= body.text.Length) continue;
                        if ("，。；：、！？）》”」".IndexOf(body.text[start]) >= 0 ||
                            "（《“「".IndexOf(body.text[start - 1]) >= 0) bad++;
                    }
                    if (bad >= bestBreaks) continue;
                    if (bestSize == 0) minSize = Mathf.Max(1, size - 1);
                    bestSize = size;
                    bestWidth = width;
                    bestBreaks = bad;
                    if (bad == 0) break;
                }
            }
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, bestWidth);
            body.fontSize = Mathf.Max(1, bestSize);
        }
    }
}

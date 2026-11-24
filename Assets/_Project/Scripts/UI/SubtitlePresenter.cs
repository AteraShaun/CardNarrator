using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 字幕效果：在桌面上随机位置浮出一行字，几秒后淡出（可同时叠多条）
    public class SubtitlePresenter : MonoBehaviour
    {
        public RectTransform Container;
        const int MaxLines = 6;
        int _active;

        public void Show(string text, Vector2? anchor = null)
        {
            if (Container == null || _active >= MaxLines || string.IsNullOrWhiteSpace(text)) return;
            var go = new GameObject("Subtitle", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
            go.transform.SetParent(Container, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            // 有触发位置时在牌堆周围随机方向散布；否则回退到桌面随机位置
            Vector2 pos;
            if (anchor.HasValue)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(130f, 300f);
                pos = anchor.Value + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                pos.x = Mathf.Clamp(pos.x, -1000f, 1000f);
                pos.y = Mathf.Clamp(pos.y, -900f, 900f);
            }
            else
            {
                pos = new Vector2(Random.Range(-1100f, 1100f), Random.Range(-650f, 650f));
            }
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(900f, 80f);
            var textComp = go.GetComponent<Text>();
            textComp.font = FontService.Get();
            textComp.text = text;
            textComp.alignment = TextAnchor.MiddleCenter;
            textComp.fontSize = 34;
            textComp.color = new Color(0.92f, 0.88f, 0.78f, 1f);
            textComp.horizontalOverflow = HorizontalWrapMode.Wrap;
            textComp.verticalOverflow = VerticalWrapMode.Overflow;
            var group = go.GetComponent<CanvasGroup>();
            _active++;
            StartCoroutine(Fade(group, go));
        }

        IEnumerator Fade(CanvasGroup group, GameObject go)
        {
            yield return new WaitForSeconds(2.2f);
            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                group.alpha = Mathf.Lerp(1f, 0f, t / 0.8f);
                yield return null;
            }
            _active--;
            Destroy(go);
        }
    }
}

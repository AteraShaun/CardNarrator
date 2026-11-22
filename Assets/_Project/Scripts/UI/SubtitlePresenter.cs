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

        public void Show(string text)
        {
            if (Container == null || _active >= MaxLines || string.IsNullOrWhiteSpace(text)) return;
            var go = new GameObject("Subtitle", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
            go.transform.SetParent(Container, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            // 桌面坐标范围约 ±1100 x ±650，字幕是"浮在桌上的字"，随相机缩放
            rt.anchoredPosition = new Vector2(Random.Range(-1100f, 1100f), Random.Range(-650f, 650f));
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

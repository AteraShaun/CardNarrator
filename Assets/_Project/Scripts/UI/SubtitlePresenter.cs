using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    // 字幕：全屏 Overlay 顶部弹幕式显示。
    // 运行时自建 ScreenSpaceOverlay Canvas（不挂 GraphicRaycaster，不拦截任何输入）；
    // 新字幕从顶部出现，已有字幕顺滑下移一格；停留后整体淡出，下方字幕上移补位。无条数上限。
    public class SubtitlePresenter : MonoBehaviour
    {
        const int FontSize = 44;
        const float SlotHeight = 92f;
        const float TopOffset = 70f;
        const float HoldSeconds = 2.4f;
        const float FadeSeconds = 0.8f;
        const float MoveSeconds = 0.15f;

        class SubtitleEntry
        {
            public RectTransform Rt;
            public CanvasGroup Group;
            public Coroutine MoveRoutine;
        }

        readonly List<SubtitleEntry> _entries = new List<SubtitleEntry>();
        RectTransform _host;

        void Awake()
        {
            // 全屏 Overlay：仅用于渲染，不挂 GraphicRaycaster，避免拦截世界画布的拖拽/点击
            var canvasGo = new GameObject("SubtitleOverlay",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _host = (RectTransform)canvasGo.transform;
        }

        public void Show(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var go = new GameObject("Subtitle",
                typeof(RectTransform), typeof(CanvasGroup), typeof(Text), typeof(Outline));
            go.transform.SetParent(_host, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(1200f, SlotHeight);

            var textComp = go.GetComponent<Text>();
            textComp.font = FontService.Get();
            textComp.text = text;
            textComp.alignment = TextAnchor.MiddleCenter;
            textComp.fontSize = FontSize;
            textComp.color = new Color(0.92f, 0.88f, 0.78f, 1f);
            textComp.horizontalOverflow = HorizontalWrapMode.Wrap;
            textComp.verticalOverflow = VerticalWrapMode.Overflow;
            textComp.raycastTarget = false;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.06f, 0.04f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var entry = new SubtitleEntry
            {
                Rt = rt,
                Group = go.GetComponent<CanvasGroup>()
            };
            _entries.Insert(0, entry);
            RefreshSlots();
            StartCoroutine(Life(entry));
        }

        // 新条目进 0 号槽，其余顺次下移；每次重排都重新发起平移动画
        void RefreshSlots()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.MoveRoutine != null) StopCoroutine(e.MoveRoutine);
                e.MoveRoutine = StartCoroutine(MoveTo(e, i));
            }
        }

        IEnumerator MoveTo(SubtitleEntry entry, int slot)
        {
            float from = entry.Rt.anchoredPosition.y;
            float to = -(TopOffset + slot * SlotHeight);
            float t = 0f;
            while (t < MoveSeconds)
            {
                t += Time.deltaTime;
                var p = entry.Rt.anchoredPosition;
                p.y = Mathf.Lerp(from, to, Mathf.Clamp01(t / MoveSeconds));
                entry.Rt.anchoredPosition = p;
                yield return null;
            }
            var q = entry.Rt.anchoredPosition;
            q.y = to;
            entry.Rt.anchoredPosition = q;
            entry.MoveRoutine = null;
        }

        IEnumerator Life(SubtitleEntry entry)
        {
            yield return new WaitForSeconds(HoldSeconds);
            float t = 0f;
            while (t < FadeSeconds)
            {
                t += Time.deltaTime;
                entry.Group.alpha = Mathf.Lerp(1f, 0f, t / FadeSeconds);
                yield return null;
            }
            _entries.Remove(entry);
            if (entry.MoveRoutine != null) StopCoroutine(entry.MoveRoutine);
            RefreshSlots();
            Destroy(entry.Rt.gameObject);
        }
    }
}

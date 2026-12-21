using UnityEngine;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 描述页与卡牌共用桌面坐标。只在翻开时选落点，之后完全由相机控制视野。
    [RequireComponent(typeof(Canvas))]
    public class DescriptionPresenter : MonoBehaviour
    {
        public GameObject Panel;
        public Text Title;
        public Text Body;
        public GameObject Blocker;
        public RectTransform KeepClear;
        [Min(0.01f)] public float OpenDuration = 0.18f;

        Canvas _table;
        CanvasGroup _page;
        RectTransform _panel, _surface;
        Vector2 _rest;
        float _openedAt, _bodyWidth;
        int _bodySize;
        bool _opening;

        void Awake()
        {
            _table = GetComponent<Canvas>();
            _panel = (RectTransform)Panel.transform;
            _surface = (RectTransform)_panel.parent;
            _page = Panel.GetComponent<CanvasGroup>();
            // 初始隐藏的文字不在 FontService.ApplyToScene 的查找范围内。
            Title.font = Body.font = FontService.Get();
            _bodySize = Body.fontSize;
            _bodyWidth = Body.rectTransform.rect.width;
            if (Blocker != null)
                Blocker.GetComponent<Button>().onClick.AddListener(Hide);
        }

        public void Show(CardData card, Vector2 anchorPosition)
        {
            if (Panel == null) return;
            Title.text = card.Name;
            Body.text = card.Description;
            Panel.SetActive(true);
            if (Blocker != null) Blocker.SetActive(true);
            PageTypesetter.Fit(Body, _bodySize, _bodyWidth);
            Body.alignment = Body.preferredWidth <= Body.rectTransform.rect.width
                ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;

            _rest = ChoosePosition(anchorPosition);
            _openedAt = Time.unscaledTime;
            _opening = true;
            AnimateOpening();
        }

        // 取桌面与视野相交的区域。相机俯视时近边较窄，用近边宽度给纸角留余地。
        Rect VisibleTable()
        {
            var table = _surface.rect;
            var cam = _table.worldCamera;
            if (!cam) return table;
            var screen = cam.pixelRect;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_surface, screen.min, cam, out var lower) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_surface, new Vector2(screen.xMax, screen.yMin), cam, out var right) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_surface, screen.max, cam, out var upper))
                return table;
            return Rect.MinMaxRect(Mathf.Max(table.xMin, lower.x), Mathf.Max(table.yMin, lower.y),
                Mathf.Min(table.xMax, right.x), Mathf.Min(table.yMax, upper.y));
        }

        Vector2 ChoosePosition(Vector2 anchor)
        {
            const float margin = 22f;
            var half = _panel.rect.size * 0.5f + Vector2.one * margin;
            var view = VisibleTable();
            var side = anchor.x > view.center.x ? -1f : 1f;
            var pos = anchor + Vector2.right * (side * (half.x + CardView.Width * 0.5f));
            // 放大到纸页比视野还大时，允许移镜阅读，仍保证整页落在桌面内。
            pos.x = ClampCenter(pos.x, half.x, view.xMin, view.xMax);
            pos.y = ClampCenter(pos.y, half.y, view.yMin, view.yMax);
            var table = _surface.rect;
            pos.x = Mathf.Clamp(pos.x, table.xMin + half.x, table.xMax - half.x);
            pos.y = Mathf.Clamp(pos.y, table.yMin + half.y, table.yMax - half.y);
            if (KeepClear)
            {
                var occupied = RectTransformUtility.CalculateRelativeRectTransformBounds(_surface, KeepClear);
                if (pos.x + half.x <= occupied.min.x || pos.x - half.x >= occupied.max.x ||
                    pos.y + half.y <= occupied.min.y || pos.y - half.y >= occupied.max.y) return pos;

                // 贴近桌边时，上方空间不足就改放在侧面，不缩小纸页。
                float above = occupied.max.y + half.y;
                float left = occupied.min.x - half.x;
                float right = occupied.max.x + half.x;
                if (above + half.y <= view.yMax) pos.y = above;
                else if (left - half.x >= view.xMin) pos.x = left;
                else if (right + half.x <= view.xMax) pos.x = right;
                else pos.y = Mathf.Min(above, table.yMax - half.y);
            }
            return pos;
        }

        static float ClampCenter(float value, float half, float min, float max)
        {
            return max - min < 2f * half ? (min + max) * 0.5f : Mathf.Clamp(value, min + half, max - half);
        }

        void Update()
        {
            if (_opening) AnimateOpening();
        }

        void AnimateOpening()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _openedAt) / Mathf.Max(0.01f, OpenDuration));
            float remaining = (1f - t) * (1f - t) * (1f - t);
            _page.alpha = 1f - remaining;
            _panel.localScale = Vector3.one * (1f - 0.08f * remaining);
            _panel.anchoredPosition3D = new Vector3(_rest.x, _rest.y - 16f * remaining, -18f * remaining);
            if (t >= 1f) _opening = false;
        }

        public void Hide()
        {
            _opening = false;
            if (Panel != null) Panel.SetActive(false);
            if (Blocker != null) Blocker.SetActive(false);
        }
    }
}

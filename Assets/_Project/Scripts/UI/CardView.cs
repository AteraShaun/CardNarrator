using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 一张卡的视图：只负责把模型（Pile 里的 id）画到正确位置，并把手势翻译成"请求"。
    // 位置永远从 Board + PileLayout 派生；拖拽时的浮空只是临时表现，不进模型。
    public class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public const float Width = 180f;
        public CardData Data;
        public Board Board;
        public int PileIndex;
        public int CardIndex;
        public GameController Controller;

        RectTransform _rt;
        Canvas _canvas;
        CanvasGroup _group;
        Image _frame;
        // 本次拖拽所带的整组视图（本卡 + 叠在它上面的卡）
        List<CardView> _subStack;
        // 抓取点与卡中心的偏移：拖拽全程保持，避免卡牌瞬移把中心吸到鼠标上
        Vector2 _grabOffset;
        Vector2 _pointerDown;
        bool _dragging;
        float _dragDistance;
        // 位移小于该值算"点击"（看描述），超过算"拖拽"（移动卡牌）
        const float ClickThreshold = 0.1f;
        // 拖拽时把卡往相机方向抬 3 个单位，悬在所有牌上方（相机在 z=-10 朝 +z 看）
        const float DragZ = -3f;

        public static CardView Build(RectTransform parent, CardData data, Board board, int pileIndex, int cardIndex, GameController controller)
        {
            // 在运行时用代码搭卡牌：卡框底图 + 中央图标 + 顶部名字条，三个子对象
            var go = new GameObject("Card_" + data.Id, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(CardView));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(Width, 270f);
            var frame = go.GetComponent<Image>();
            frame.sprite = controller.CardFrame;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = (RectTransform)iconGo.transform;
            // 150 × 175 的竖幅插画，避开顶部卡名、两侧麦穗和底部印记。
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(15f, 30f);
            iconRt.offsetMax = new Vector2(-15f, -65f);
            var icon = iconGo.GetComponent<Image>();
            icon.sprite = controller.GetIcon(data.Id);
            icon.preserveAspect = true;

            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(go.transform, false);
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchorMin = new Vector2(0.5f, 1f);
            nameRt.anchorMax = new Vector2(0.5f, 1f);
            // 世界画布会随镜头放大，按两倍分辨率生成字形，保持近看清晰。
            const int textScale = 2;
            nameRt.sizeDelta = new Vector2(158f, 50f) * textScale;
            nameRt.localScale = Vector3.one / textScale;
            nameRt.anchoredPosition = new Vector2(0f, -27f);
            var nameText = nameGo.GetComponent<Text>();
            nameText.font = FontService.Get();
            nameText.text = data.Name;
            nameText.fontSize = 26 * textScale;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = new Color(0.12f, 0.09f, 0.06f, 1f);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            // 叠牌时只露出一行标题，按实际字宽缩小长卡名，保留两侧边距。
            float titleWidth = nameText.preferredWidth;
            if (titleWidth > nameRt.rect.width)
                nameText.fontSize = Mathf.Max(1, Mathf.FloorToInt(nameText.fontSize * nameRt.rect.width / titleWidth));

            var view = go.GetComponent<CardView>();
            view.Data = data;
            view.Board = board;
            view.PileIndex = pileIndex;
            view.CardIndex = cardIndex;
            view.Controller = controller;
            view._rt = rt;
            view._canvas = controller.TableCanvas;
            view._group = go.GetComponent<CanvasGroup>();
            view._frame = frame;
            view.UpdatePosition();
            return view;
        }

        Coroutine _pulse;

        // 配方命中提示：整张卡框闪一次金色并渐隐回原色；
        // 再次触发时先停掉旧脉冲，避免叠加闪烁
        public void Pulse(Color color, float duration)
        {
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = StartCoroutine(PulseRoutine(color, duration));
        }

        IEnumerator PulseRoutine(Color color, float duration)
        {
            _frame.color = color;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _frame.color = Color.Lerp(color, Color.white, t / duration);
                yield return null;
            }
            _frame.color = Color.white;
            _pulse = null;
        }

        public void UpdatePosition()
        {
            // 模型一变就重算位置；模型里已经没有这张卡时把自己销毁
            if (Board == null || PileIndex >= Board.Piles.Count || CardIndex >= Board.GetPile(PileIndex).Cards.Count)
            {
                Destroy(gameObject);
                return;
            }
            // 每张卡的位置由模型逐卡存储，视图直接读取
            _rt.anchoredPosition = Board.GetPile(PileIndex).Cards[CardIndex].Position;
            _rt.SetAsLastSibling();
        }

        public Vector2 GetAnchoredPosition() => _rt.anchoredPosition;

        // 浮现时的偏移仅属于视图。进度到 1 时回到模型中的精确落点。
        public void SetReveal(float progress)
        {
            _group.alpha = progress;
            _rt.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, progress);
            _rt.anchoredPosition = Board.GetPile(PileIndex).Cards[CardIndex].Position
                + Vector2.down * (24f * (1f - progress));
        }

        // 设置本卡相对画布的 z 抬升（浮空效果），x/y 不受影响
        void SetLift(float z)
        {
            var p = _rt.localPosition;
            p.z = z;
            _rt.localPosition = p;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // 回合结算中禁止操作；任意卡都可拖，并带动叠在它上面的整组卡
            if (!Controller.InputEnabled) return;
            Controller.Reveal.Finish();
            _subStack = Controller.GetSubStackViews(this);
            _dragging = true;
            _dragDistance = 0f;
            _pointerDown = ToLocal(eventData);
            // 记录抓取偏移：卡牌保持被抓时的相对位置，不瞬移到鼠标中心
            _grabOffset = _rt.anchoredPosition - _pointerDown;
            // 拖拽中的表现：整组一起 z 轴浮空；被拖的卡半透明、不挡射线、置顶渲染
            _group.alpha = 0.9f;
            _group.blocksRaycasts = false;
            // 按组内原顺序把整组作为一个连续块移到最上层：
            // 既保证整组压在静止卡之上，又保持组内"后叠的卡压住先叠卡下半部"的扇面关系
            foreach (var v in _subStack)
            {
                v.SetLift(DragZ);
                v._rt.SetAsLastSibling();
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            var local = ToLocal(eventData);
            // 累加位移，用于松开时区分"点击"还是"拖拽"
            var delta = local - _pointerDown;
            _dragDistance += delta.magnitude;
            _pointerDown = local;
            // 卡中心 = 鼠标位置 + 抓取偏移，手感是"捏着抓到的那一点拖"
            _rt.anchoredPosition = local + _grabOffset;
            // 组内其他卡同步平移，保持相对间距
            foreach (var v in _subStack)
                if (v != this) v._rt.anchoredPosition += delta;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            // 整组 z 抬升归零
            foreach (var v in _subStack)
                v.SetLift(0f);
            _subStack = null;
            // 恢复常态外观，把落点交给控制器做"能不能放"的裁决
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            // 落点以卡中心为准（落桌成堆时锚点就是它），而不是鼠标位置
            if (_dragDistance > ClickThreshold) Controller.OnCardDropped(this, _rt.anchoredPosition);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // uGUI 拖完也会补发点击，这里用位移阈值把它过滤掉
            if (!Controller.InputEnabled || _dragDistance > ClickThreshold) return;
            Controller.ShowDescription(Data, GetAnchoredPosition());
        }

        Vector2 ToLocal(PointerEventData eventData)
        {
            // 屏幕坐标 → 画布本地坐标。世界空间画布必须传渲染相机，否则换算会错位
            var cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Controller.WorldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.GetComponent<RectTransform>(), eventData.position, cam, out var local);
            return local;
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    public class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public CardData Data;
        public Board Board;
        public int PileIndex;
        public int CardIndex;
        public GameController Controller;

        RectTransform _rt;
        Canvas _canvas;
        CanvasGroup _group;
        Vector2 _pointerDown;
        bool _dragging;
        float _dragDistance;
        const float ClickThreshold = 10f;
        const float DragZ = -3f;

        public static CardView Build(RectTransform parent, CardData data, Board board, int pileIndex, int cardIndex, GameController controller)
        {
            var go = new GameObject("Card_" + data.Id, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(CardView));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(180f, 270f);
            go.GetComponent<Image>().sprite = controller.CardFrame;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = (RectTransform)iconGo.transform;
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(120f, 120f);
            iconRt.anchoredPosition = new Vector2(0f, 15f);
            iconGo.GetComponent<Image>().sprite = controller.GetIcon(data.Id);

            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(go.transform, false);
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchorMin = new Vector2(0.5f, 1f);
            nameRt.anchorMax = new Vector2(0.5f, 1f);
            nameRt.sizeDelta = new Vector2(170f, 50f);
            nameRt.anchoredPosition = new Vector2(0f, -27f);
            var nameText = nameGo.GetComponent<Text>();
            nameText.font = FontService.Get();
            nameText.text = data.Name;
            nameText.fontSize = 26;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = new Color(0.12f, 0.09f, 0.06f, 1f);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var view = go.GetComponent<CardView>();
            view.Data = data;
            view.Board = board;
            view.PileIndex = pileIndex;
            view.CardIndex = cardIndex;
            view.Controller = controller;
            view._rt = rt;
            view._canvas = controller.TableCanvas;
            view._group = go.GetComponent<CanvasGroup>();
            view.UpdatePosition();
            return view;
        }

        public void UpdatePosition()
        {
            if (Board == null || PileIndex >= Board.Piles.Count || CardIndex >= Board.GetPile(PileIndex).CardIds.Count)
            {
                Destroy(gameObject);
                return;
            }
            _rt.anchoredPosition = PileLayout.GetCardPosition(Board.GetPile(PileIndex), CardIndex);
            _rt.SetAsLastSibling();
        }

        public bool IsTopCard()
        {
            var pile = Board.GetPile(PileIndex);
            return pile.CardIds.Count > 0 && pile.CardIds[pile.CardIds.Count - 1] == Data.Id;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!Controller.InputEnabled || !IsTopCard()) return;
            _dragging = true;
            _dragDistance = 0f;
            _pointerDown = ToLocal(eventData);
            _group.alpha = 0.9f;
            _group.blocksRaycasts = false;
            var p = _rt.localPosition;
            p.z = DragZ;
            _rt.localPosition = p;
            _rt.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            var local = ToLocal(eventData);
            _dragDistance += Vector2.Distance(_pointerDown, local);
            _pointerDown = local;
            _rt.anchoredPosition = local;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            var p = _rt.localPosition;
            p.z = 0f;
            _rt.localPosition = p;
            var local = ToLocal(eventData);
            if (_dragDistance > ClickThreshold) Controller.OnCardDropped(this, local);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_dragDistance > ClickThreshold) return;
            Controller.ShowDescription(Data, _rt.anchoredPosition);
        }

        Vector2 ToLocal(PointerEventData eventData)
        {
            var cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Controller.WorldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.GetComponent<RectTransform>(), eventData.position, cam, out var local);
            return local;
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardNarrator.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuUnderline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        public RectTransform Rule;

        Button _button;
        bool _hovered, _selected;
        float _amount;

        void Awake() => _button = GetComponent<Button>();

        public void OnPointerEnter(PointerEventData e) => _hovered = true;
        public void OnPointerExit(PointerEventData e) => _hovered = false;
        public void OnSelect(BaseEventData e) => _selected = true;
        public void OnDeselect(BaseEventData e) => _selected = false;

        void Update()
        {
            bool show = (_hovered || _selected) && _button.IsInteractable();
            float target = show ? 1f : 0f;
            if (_amount == target) return;
            _amount = Mathf.MoveTowards(_amount, target, Time.unscaledDeltaTime * 6f);
            Rule.localScale = new Vector3(Mathf.SmoothStep(0f, 1f, _amount), 1f, 1f);
        }
    }
}

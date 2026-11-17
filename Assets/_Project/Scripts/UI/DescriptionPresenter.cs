using UnityEngine;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    public class DescriptionPresenter : MonoBehaviour
    {
        public GameObject Panel;
        public Text Title;
        public Text Body;
        public GameObject Blocker;

        public void Show(CardData card, Vector2 anchorPosition)
        {
            if (Panel == null) return;
            Title.text = card.Name;
            Body.text = card.Description;
            var rt = (RectTransform)Panel.transform;
            rt.anchoredPosition = new Vector2(
                Mathf.Clamp(anchorPosition.x + 360f, -1220f, 1220f),
                Mathf.Clamp(anchorPosition.y, -790f, 790f));
            Panel.SetActive(true);
            if (Blocker != null) Blocker.SetActive(true);
        }

        public void Hide()
        {
            if (Panel != null) Panel.SetActive(false);
            if (Blocker != null) Blocker.SetActive(false);
        }
    }
}

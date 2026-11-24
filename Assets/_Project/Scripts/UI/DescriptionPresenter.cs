using UnityEngine;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 翻开的笔记本：显示被点击卡牌的描述。面板是桌面上的物件，
    // 会贴到被点击卡牌右侧，并夹在桌面范围内。
    public class DescriptionPresenter : MonoBehaviour
    {
        public GameObject Panel;
        public Text Title;
        public Text Body;
        public GameObject Blocker;

        void Awake()
        {
            // 运行时绑定拦截层点击回调：编辑器期绑定的 lambda 无法序列化进场景，
            // 会导致关闭回调丢失，这里统一在 Awake 重挂
            if (Blocker != null)
                Blocker.GetComponent<Button>().onClick.AddListener(Hide);
        }

        public void Show(CardData card, Vector2 anchorPosition)
        {
            if (Panel == null) return;
            Title.text = card.Name;
            Body.text = card.Description;
            // 面板中心放在卡牌右下方 360 处，再夹在桌面 (3000x2000) 范围内
            var rt = (RectTransform)Panel.transform;
            rt.anchoredPosition = new Vector2(
                Mathf.Clamp(anchorPosition.x + 360f, -1220f, 1220f),
                Mathf.Clamp(anchorPosition.y, -790f, 790f));
            Panel.SetActive(true);
            if (Blocker != null) Blocker.SetActive(true);
        }

        public void Hide()
        {
            // 点击桌面任意处（拦截层）或结束回合时收起
            if (Panel != null) Panel.SetActive(false);
            if (Blocker != null) Blocker.SetActive(false);
        }
    }
}

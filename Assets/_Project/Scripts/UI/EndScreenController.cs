using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 结局场景：按 SceneTransfer.EndingId 查 endings.csv，
    // 左侧结局牌与右侧正文共用同一条记录，按钮独立于正文。
    public class EndScreenController : MonoBehaviour
    {
        public TextAsset EndingsCsv;
        public Image Illustration;
        public Text Title;
        public Text Chapter;
        public Text Message;
        public Sprite DeathRed;
        public Sprite DeathGray;
        public Sprite VictoryGold;
        public Button RestartButton;
        public Button MenuButton;
        float _lastScale;
        int _maxSize;
        float _pageWidth;

        void Start()
        {
            FontService.ApplyToScene();
            EndingData ending = null;
            try
            {
                foreach (var e in new EndingsCsvParser().Parse(EndingsCsv != null ? EndingsCsv.text : ""))
                    if (e.Id == SceneTransfer.EndingId) { ending = e; break; }
            }
            catch (ImportException) { }
            if (ending == null)
                ending = new EndingData { Id = "unknown", Text = "故事在这里结束了。", BackgroundKey = "death_gray" };

            Message.text = ending.Text;
            _maxSize = Message.fontSize;
            _pageWidth = Message.rectTransform.rect.width;
            Canvas.preWillRenderCanvases += FitMessage;
            switch (ending.BackgroundKey)
            {
                case "death_red": ShowCard(DeathRed, "归乡", "III"); break;
                case "victory_gold": ShowCard(VictoryGold, "完美透镜", "II"); break;
                default: ShowCard(DeathGray, "第十三粒种子", "I"); break;
            }
            if (RestartButton != null)
                RestartButton.onClick.AddListener(() =>
                {
                    SceneTransfer.ContinueFromSave = false;
                    SceneManager.LoadScene("Game");
                });
            if (MenuButton != null)
                MenuButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        }

        void OnDestroy() => Canvas.preWillRenderCanvases -= FitMessage;

        // 旧版 uGUI 的 Best Fit 在多段中文上可能直接降到最小号。
        // 用当前字体的实际换行高度选字号，只有首次显示或屏幕缩放变化时重算。
        void FitMessage()
        {
            if (Mathf.Approximately(_lastScale, Message.pixelsPerUnit)) return;
            _lastScale = Message.pixelsPerUnit;
            PageTypesetter.Fit(Message, _maxSize, _pageWidth);
        }

        void ShowCard(Sprite image, string title, string number)
        {
            Illustration.sprite = image;
            Chapter.text = "结  局    ·    " + number;
            Title.text = title;
        }
    }
}

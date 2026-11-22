using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 结局场景：按 SceneTransfer.EndingId 查 endings.csv，
    // 显示对应文本与背景图，提供重新开始 / 返回主菜单。
    public class EndScreenController : MonoBehaviour
    {
        public TextAsset EndingsCsv;
        public Image Background;
        public Text Message;
        public Sprite DeathRed;
        public Sprite DeathGray;
        public Sprite VictoryGold;
        public Button RestartButton;
        public Button MenuButton;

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

            if (Message != null) Message.text = ending.Text;
            if (Background != null)
            {
                switch (ending.BackgroundKey)
                {
                    case "death_red": Background.sprite = DeathRed; break;
                    case "victory_gold": Background.sprite = VictoryGold; break;
                    default: Background.sprite = DeathGray; break;
                }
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
    }
}

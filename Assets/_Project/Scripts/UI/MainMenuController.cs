using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 主菜单：继续（有存档才可点）/ 新游戏（清存档）/ 退出
    public class MainMenuController : MonoBehaviour
    {
        public Button ContinueButton;
        public Button NewGameButton;
        public Button QuitButton;

        void Start()
        {
            FontService.ApplyToScene();
            if (ContinueButton != null)
            {
                ContinueButton.interactable = SaveManager.Default().IsValid();
                ContinueButton.onClick.AddListener(() =>
                {
                    SceneTransfer.ContinueFromSave = true;
                    SceneManager.LoadScene("Game");
                });
            }
            if (NewGameButton != null)
            {
                NewGameButton.onClick.AddListener(() =>
                {
                    SceneTransfer.ContinueFromSave = false;
                    SaveManager.Default().Delete();
                    SceneManager.LoadScene("Game");
                });
            }
            if (QuitButton != null)
                QuitButton.onClick.AddListener(() => Application.Quit());
        }
    }
}

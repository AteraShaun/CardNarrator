using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CardNarrator.UI;

namespace CardNarrator.Editor
{
    // 一次性引导工具（菜单 "Card Narrator/Build All" 或批处理 -executeMethod）：
    // 生成占位美术与音效 → 导入精灵设置 → 用代码搭三个场景 → 配置构建顺序。
    // 场景用代码生成而不是手工摆放，是为了随时可一键重建、避免手改漂移。
    public static class ProjectBootstrapper
    {
        [MenuItem("Card Narrator/Build All")]
        public static void BuildAll()
        {
            ArtGenerator.GenerateAll();
            AudioGenerator.GenerateAll();
            AssetDatabase.Refresh();
            ConfigureSprites();
            CreateMainMenuScene();
            CreateGameScene();
            CreateEndScene();
            SetBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[CardNarrator] 资源与场景生成完成");
        }

        static void ConfigureSprites()
        {
            foreach (var path in Directory.GetFiles(ArtGenerator.ArtDir, "*.png"))
            {
                var rel = path.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(rel) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        static Sprite LoadSprite(string name)
            => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtGenerator.ArtDir}/{name}.png");

        static TextAsset LoadCsv(string name)
            => AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/_Project/Resources/Data/{name}.csv");

        static GameObject NewGo(string name, Transform parent, params System.Type[] components)
        {
            var go = components == null || components.Length == 0
                ? new GameObject(name)
                : new GameObject(name, components);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static Camera CreateCamera(Scene scene, bool orthographic, float size)
        {
            var go = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(go, scene);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.045f, 0.03f);
            cam.orthographic = orthographic;
            if (orthographic) cam.orthographicSize = size;
            cam.farClipPlane = 100f;
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
            AddUrpData(cam);
            return cam;
        }

        static void AddUrpData(Camera cam)
        {
            if (GraphicsSettings.defaultRenderPipeline == null) return;
            var type = System.Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (type != null) cam.gameObject.AddComponent(type);
        }

        static Canvas CreateCanvas(Scene scene, string name, RenderMode mode, Vector2 size, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = mode;
            if (mode == RenderMode.ScreenSpaceOverlay)
            {
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<CanvasScaler>());
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = size;
                rt.localScale = Vector3.one * scale;
            }
            return canvas;
        }

        static void CreateEventSystem(Scene scene)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(go, scene);
        }

        static Text CreateText(Transform parent, string content, int size, Vector2 anchoredPos, Vector2 sizeDelta, TextAnchor anchor, Color color)
        {
            var go = NewGo("Text", parent, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var text = go.GetComponent<Text>();
            text.text = content;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Image CreateImage(Transform parent, Sprite sprite, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = NewGo("Image", parent, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        static Image CreateFullScreenImage(Transform parent, Sprite sprite, Color color)
        {
            var img = CreateImage(parent, sprite, Vector2.zero, new Vector2(1920f, 1080f), color);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        static Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size)
        {
            var go = NewGo("Button_" + label, parent, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.22f, 0.17f, 0.11f, 0.95f);
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.32f, 0.25f, 0.16f, 1f);
            colors.pressedColor = new Color(0.15f, 0.11f, 0.07f, 1f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;
            CreateText(go.transform, label, 34, Vector2.zero, size, TextAnchor.MiddleCenter, new Color(0.92f, 0.88f, 0.78f));
            return btn;
        }

        static void CreateMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(scene, false, 0f);
            CreateEventSystem(scene);
            var canvas = CreateCanvas(scene, "MenuCanvas", RenderMode.ScreenSpaceOverlay, Vector2.zero, 1f);
            CreateFullScreenImage(canvas.transform, LoadSprite("table"), new Color(0.55f, 0.50f, 0.45f));
            CreateText(canvas.transform, "CARD NARRATOR", 88, new Vector2(0f, 280f), new Vector2(1200f, 140f), TextAnchor.MiddleCenter, new Color(0.93f, 0.88f, 0.75f));
            CreateText(canvas.transform, "卡 牌 叙 事 者", 40, new Vector2(0f, 190f), new Vector2(800f, 80f), TextAnchor.MiddleCenter, new Color(0.72f, 0.66f, 0.54f));
            var continueBtn = CreateButton(canvas.transform, "继续", new Vector2(0f, -80f), new Vector2(360f, 90f));
            var newBtn = CreateButton(canvas.transform, "新游戏", new Vector2(0f, -200f), new Vector2(360f, 90f));
            var quitBtn = CreateButton(canvas.transform, "退出", new Vector2(0f, -320f), new Vector2(360f, 90f));
            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            SceneManager.MoveGameObjectToScene(controller.gameObject, scene);
            controller.ContinueButton = continueBtn;
            controller.NewGameButton = newBtn;
            controller.QuitButton = quitBtn;
            SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        static void CreateGameScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera(scene, true, 5.4f);
            CreateEventSystem(scene);

            // 唯一的画布：桌面世界（3000x2000 画布单位，scale 0.01）。
            // 1 画布单位 = 0.01 世界单位；正交 5.4 时屏幕纵向正好 1080 画布单位，
            // 所以默认缩放比例下 1 画布单位 ≈ 1 像素，之后的所有尺寸都按"像素"直觉来摆。
            var tableCanvas = CreateCanvas(scene, "TableCanvas", RenderMode.WorldSpace, new Vector2(3000f, 2000f), 0.01f);
            tableCanvas.worldCamera = cam;

            // 桌面背景（世界层最底，不接收点击）
            var tableBg = CreateImage(tableCanvas.transform, LoadSprite("table"), Vector2.zero, new Vector2(3000f, 2000f), new Color(0.95f, 0.92f, 0.86f));
            var tableBgRt = tableBg.rectTransform;
            tableBgRt.anchorMin = Vector2.zero;
            tableBgRt.anchorMax = Vector2.one;
            tableBgRt.offsetMin = Vector2.zero;
            tableBgRt.offsetMax = Vector2.zero;
            tableBg.raycastTarget = false;

            // 卡牌容器（GameController 往里动态生成卡牌视图）
            var cardRoot = NewGo("Cards", tableCanvas.transform, typeof(RectTransform));
            var cardRootRt = (RectTransform)cardRoot.transform;
            cardRootRt.anchorMin = cardRootRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRootRt.sizeDelta = new Vector2(3000f, 2000f);
            cardRootRt.anchoredPosition = Vector2.zero;

            // 字幕容器（铺满桌面）
            var subGo = NewGo("Subtitles", tableCanvas.transform, typeof(RectTransform));
            var subRt = (RectTransform)subGo.transform;
            subRt.anchorMin = Vector2.zero;
            subRt.anchorMax = Vector2.one;
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;

            // 描述面板的全桌拦截层（位于面板与怀表下方，默认关闭）：
            // 面板打开时挡住所有卡牌点击，点桌面任意处即收起。
            var blocker = NewGo("PanelBlocker", tableCanvas.transform, typeof(RectTransform), typeof(Image), typeof(Button));
            var blockerRt = (RectTransform)blocker.transform;
            blockerRt.anchorMin = Vector2.zero;
            blockerRt.anchorMax = Vector2.one;
            blockerRt.offsetMin = Vector2.zero;
            blockerRt.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            blocker.GetComponent<Image>().raycastTarget = true;
            blocker.SetActive(false);

            // 笔记本描述面板（桌上的物件，运行时贴到被点击的卡牌旁）
            var panel = NewGo("DescriptionPanel", tableCanvas.transform, typeof(RectTransform), typeof(Image));
            var panelRt = (RectTransform)panel.transform;
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = new Vector2(0f, 200f);
            panelRt.sizeDelta = new Vector2(560f, 420f);
            panel.GetComponent<Image>().sprite = LoadSprite("notebook");
            var title = CreateText(panel.transform, "", 36, new Vector2(0f, 130f), new Vector2(440f, 70f), TextAnchor.MiddleCenter, new Color(0.16f, 0.12f, 0.08f));
            var body = CreateText(panel.transform, "", 26, new Vector2(0f, -30f), new Vector2(440f, 230f), TextAnchor.UpperLeft, new Color(0.18f, 0.14f, 0.10f));
            panel.SetActive(false);

            // 怀表回合结束按钮（桌上的物件，默认视角右下角可见）
            var turnGo = NewGo("TurnButton", tableCanvas.transform, typeof(RectTransform), typeof(Image), typeof(Button));
            var turnRt = (RectTransform)turnGo.transform;
            turnRt.anchorMin = turnRt.anchorMax = new Vector2(0.5f, 0.5f);
            turnRt.anchoredPosition = new Vector2(900f, -430f);
            turnRt.sizeDelta = new Vector2(300f, 300f);
            turnGo.GetComponent<Image>().sprite = LoadSprite("watch");
            var turnBtn = turnGo.GetComponent<Button>();
            CreateText(turnGo.transform, "回合结束", 30, new Vector2(0f, -112f), new Vector2(300f, 50f), TextAnchor.MiddleCenter, new Color(0.20f, 0.15f, 0.08f));

            // 回合数（桌上的字牌，默认视角左下角可见）
            var turnText = CreateText(tableCanvas.transform, "回合 1", 32, new Vector2(-900f, -430f), new Vector2(360f, 60f), TextAnchor.MiddleLeft, new Color(0.85f, 0.80f, 0.68f));

            // 数据错误提示（桌面中央，仅在 CSV 配置出错时显示）
            var errorGo = NewGo("ErrorText", tableCanvas.transform, typeof(RectTransform), typeof(Text));
            var errorRt = (RectTransform)errorGo.transform;
            errorRt.anchorMin = errorRt.anchorMax = new Vector2(0.5f, 0.5f);
            errorRt.anchoredPosition = Vector2.zero;
            errorRt.sizeDelta = new Vector2(1200f, 300f);
            var errorText = errorGo.GetComponent<Text>();
            errorText.fontSize = 28;
            errorText.color = new Color(0.90f, 0.35f, 0.30f);
            errorText.alignment = TextAnchor.MiddleCenter;
            errorGo.SetActive(false);

            var description = tableCanvas.gameObject.AddComponent<DescriptionPresenter>();
            description.Panel = panel;
            description.Title = title;
            description.Body = body;
            description.Blocker = blocker;
            blocker.GetComponent<Button>().onClick.AddListener(() => description.Hide());

            var subtitle = tableCanvas.gameObject.AddComponent<SubtitlePresenter>();
            subtitle.Container = subRt;

            var audio = cam.gameObject.AddComponent<AudioService>();
            cam.gameObject.AddComponent<CameraController>();

            var controller = new GameObject("GameController").AddComponent<GameController>();
            SceneManager.MoveGameObjectToScene(controller.gameObject, scene);
            controller.CardsCsv = LoadCsv("cards");
            controller.RecipesCsv = LoadCsv("recipes");
            controller.InitialCsv = LoadCsv("initial");
            controller.EndingsCsv = LoadCsv("endings");
            controller.WorldCamera = cam;
            controller.TableCanvas = tableCanvas;
            controller.CardRoot = cardRootRt;
            controller.TurnButton = turnBtn;
            controller.TurnText = turnText;
            controller.ErrorText = errorText;
            controller.Subtitle = subtitle;
            controller.Description = description;
            controller.Audio = audio;
            controller.CardFrame = LoadSprite("card_frame");
            controller.Icons = Enumerable.Range(0, 8).Select(i => LoadSprite($"icon_{i}")).ToArray();
            SaveScene(scene, "Assets/Scenes/Game.unity");
        }

        static void CreateEndScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(scene, false, 0f);
            CreateEventSystem(scene);
            var canvas = CreateCanvas(scene, "EndCanvas", RenderMode.ScreenSpaceOverlay, Vector2.zero, 1f);
            var bg = CreateFullScreenImage(canvas.transform, LoadSprite("end_bleed_death"), Color.white);
            CreateText(canvas.transform, "结 局", 64, new Vector2(0f, 300f), new Vector2(600f, 100f), TextAnchor.MiddleCenter, new Color(0.90f, 0.85f, 0.75f));
            var message = CreateText(canvas.transform, "", 44, new Vector2(0f, 0f), new Vector2(1200f, 260f), TextAnchor.MiddleCenter, new Color(0.94f, 0.90f, 0.80f));
            var restart = CreateButton(canvas.transform, "重新开始", new Vector2(0f, -260f), new Vector2(360f, 90f));
            var menu = CreateButton(canvas.transform, "返回主菜单", new Vector2(0f, -380f), new Vector2(360f, 90f));
            var controller = new GameObject("EndScreenController").AddComponent<EndScreenController>();
            SceneManager.MoveGameObjectToScene(controller.gameObject, scene);
            controller.EndingsCsv = LoadCsv("endings");
            controller.Background = bg;
            controller.Message = message;
            controller.DeathRed = LoadSprite("end_revenge_death");
            controller.DeathGray = LoadSprite("end_bleed_death");
            controller.VictoryGold = LoadSprite("end_revenge_done");
            controller.RestartButton = restart;
            controller.MenuButton = menu;
            SaveScene(scene, "Assets/Scenes/End.unity");
        }

        static void SaveScene(Scene scene, string path)
            => EditorSceneManager.SaveScene(scene, path);

        static void SetBuildSettings()
        {
            // 场景顺序 = 启动顺序：主菜单 → 游戏 → 结局
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/End.unity", true)
            };
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    // 游戏场景的组装点/总控：加载数据、搭起模型层，并把视图、音效、结局等真实实现
    // 注入到 TurnManager 的 EffectContext 里（相当于手写的依赖注入）。
    public class GameController : MonoBehaviour
    {
        public TextAsset CardsCsv;
        public TextAsset RecipesCsv;
        public TextAsset HazardsCsv;
        public TextAsset InitialCsv;
        public TextAsset EndingsCsv;
        public Camera WorldCamera;
        public Canvas TableCanvas;
        public RectTransform CardRoot;
        public Button TurnButton;
        public Text TurnText;
        public Text ErrorText;
        public SubtitlePresenter Subtitle;
        public DescriptionPresenter Description;
        public AudioService Audio;
        public Sprite CardFrame;
        public Sprite[] Icons = new Sprite[8];

        public bool InputEnabled { get; private set; } = true;

        // 桌面范围 = 画布 3000x2000 的一半，与引导脚本里的世界画布尺寸一致
        static readonly Vector2 TableHalf = new Vector2(1500f, 1000f);

        GameDatabase _db;
        Board _board;
        TurnManager _turnManager;
        SaveManager _save;
        // 与 _board.Piles 平行的视图索引，供拖组时查"本卡及其上方的视图"
        readonly List<List<CardView>> _pileViews = new List<List<CardView>>();
        bool _endingFired;

        public Sprite GetIcon(int id)
        {
            if (id >= 0 && id < Icons.Length && Icons[id] != null) return Icons[id];
            return CardFrame;
        }

        void Start()
        {
            FontService.ApplyToScene();
            _save = SaveManager.Default();
            // 数据层先建：CSV 解析失败会带行号报错，直接显示在桌面上
            try
            {
                _db = GameDatabase.Load(
                    CardsCsv != null ? CardsCsv.text : "",
                    RecipesCsv != null ? RecipesCsv.text : "",
                    HazardsCsv != null ? HazardsCsv.text : "",
                    InitialCsv != null ? InitialCsv.text : "",
                    EndingsCsv != null ? EndingsCsv.text : "");
            }
            catch (ImportException ex)
            {
                Fail(ex.Message);
                return;
            }

            _board = new Board();
            // 模型每次变化 → 全量重建视图（demo 规模下的最简同步方案）
            _board.Changed += RefreshViews;

            // 效果注册表：CSV 里的类型字符串在这里映射到具体效果类
            var registry = new EffectRegistry();
            registry.Register("subtitle", new SubtitleEffect());
            registry.Register("sound", new SoundEffect());
            registry.Register("death", new DeathEffect());
            registry.Register("victory", new VictoryEffect());

            _turnManager = new TurnManager(_board, _db.Recipes, _db.Hazards, new UnityRandomAdapter(), registry);
            // 三个 sink 把"效果要做什么"接到真实实现：弹字幕、播音效、切结局
            _turnManager.Context.SubtitleSink = (text, origin) => { if (Subtitle != null) Subtitle.Show(text, origin); };
            _turnManager.Context.SoundSink = file => { if (Audio != null) Audio.Play(file); };
            _turnManager.Context.EndingSink = OnEnding;

            // "继续"读档；否则按初始配置摆好固定开局
            if (SceneTransfer.ContinueFromSave && _save.IsValid())
            {
                var data = _save.Load();
                _turnManager.SetTurnNumber(data.turnNumber);
                var piles = new List<Pile>();
                foreach (var ps in data.piles)
                {
                    var pile = new Pile();
                    for (int i = 0; i < ps.ids.Count; i++)
                        pile.Cards.Add(new PileCard(ps.ids[i], ps.positions[i]));
                    piles.Add(pile);
                }
                _board.AddPilesSilently(piles);
            }
            else
            {
                // 旧档作废：继续但存档无效时直接开新局
                if (SceneTransfer.ContinueFromSave) _save.Delete();
                var positions = new[]
                {
                    new Vector2(-600f, -150f), new Vector2(-200f, -150f),
                    new Vector2(200f, -150f), new Vector2(600f, -150f)
                };
                for (int i = 0; i < _db.InitialCards.Count; i++)
                {
                    var pos = i < positions.Length ? positions[i] : new Vector2(-600f + i * 120f, -150f);
                    _board.AddPile(new Pile(pos, new[] { _db.InitialCards[i] }));
                }
            }
            RefreshViews();
            TurnButton.onClick.AddListener(() => StartCoroutine(EndTurnRoutine()));
            TurnText.text = "回合 " + _turnManager.TurnNumber;
            if (Description != null) Description.Hide();
        }

        void OnEnding(string endingId)
        {
            // 死亡/胜利：清掉存档（这局结束了），延迟一会儿切结局场景
            if (_endingFired) return;
            _endingFired = true;
            InputEnabled = false;
            _save.Delete();
            StartCoroutine(GotoEnd(endingId));
        }

        IEnumerator GotoEnd(string endingId)
        {
            yield return new WaitForSeconds(1.4f);
            SceneTransfer.EndingId = endingId;
            SceneManager.LoadScene("End");
        }

        IEnumerator EndTurnRoutine()
        {
            if (!InputEnabled || _endingFired) yield break;
            // 结算期间锁输入，防止玩家在模型变化中途继续拖牌
            InputEnabled = false;
            if (Description != null) Description.Hide();
            _turnManager.EndTurn();
            // 逐事件留 0.35 秒节奏，让玩家看得清每一堆发生了什么
            foreach (var ev in _turnManager.LastEvents)
            {
                if (_endingFired) yield break;
                yield return new WaitForSeconds(0.35f);
            }
            if (!_endingFired)
            {
                TurnText.text = "回合 " + _turnManager.TurnNumber;
                // 回合结束自动存档（牌堆构成与位置、回合数）
                var data = new SaveData { turnNumber = _turnManager.TurnNumber };
                foreach (var pile in _board.Piles)
                    data.piles.Add(new PileState(pile.Cards));
                _save.Save(data);
                InputEnabled = true;
            }
        }

        public void OnCardDropped(CardView view, Vector2 localPosition)
        {
            if (!InputEnabled) return;
            // 裁决交给 Core 层纯函数：吸附入堆 / 桌面成堆 / 弹回
            var decision = DropResolver.Resolve(
                _board.Piles, view.PileIndex, view.CardIndex, localPosition, TableHalf);
            switch (decision.Action)
            {
                case DropAction.StackOntoPile:
                    _board.MoveStack(view.PileIndex, view.CardIndex, decision.TargetPile);
                    break;
                case DropAction.NewPile:
                    _board.MoveStackToNewPile(view.PileIndex, view.CardIndex, decision.Anchor);
                    break;
                default:
                    RefreshViews(); // 弹回原位（模型未变，刷新即还原）
                    break;
            }
        }

        void RefreshViews()
        {
            // 销毁所有卡牌视图，按当前模型全量重建（简单可靠，规模大了再换增量更新）
            if (CardRoot == null) return;
            for (int i = CardRoot.childCount - 1; i >= 0; i--)
                Destroy(CardRoot.GetChild(i).gameObject);
            _pileViews.Clear();
            for (int p = 0; p < _board.Piles.Count; p++)
            {
                var views = new List<CardView>();
                for (int c = 0; c < _board.Piles[p].Cards.Count; c++)
                    views.Add(CardView.Build(CardRoot, _db.GetCard(_board.Piles[p].Cards[c].Id), _board, p, c, this));
                _pileViews.Add(views);
            }
        }

        // 拖任意一张卡时，返回"本卡 + 叠在它上面的卡"的视图列表
        public List<CardView> GetSubStackViews(CardView view)
        {
            if (view == null || view.PileIndex < 0 || view.PileIndex >= _pileViews.Count)
                return new List<CardView>();
            var list = _pileViews[view.PileIndex];
            if (view.CardIndex < 0 || view.CardIndex >= list.Count) return new List<CardView>();
            return list.GetRange(view.CardIndex, list.Count - view.CardIndex);
        }

        public void ShowDescription(CardData card, Vector2 position)
        {
            if (Description != null) Description.Show(card, position);
        }

        void Fail(string message)
        {
            // 数据错误不是崩溃，而是把带行号的提示摆在桌面上
            InputEnabled = false;
            if (TurnButton != null) TurnButton.interactable = false;
            if (ErrorText != null)
            {
                ErrorText.gameObject.SetActive(true);
                ErrorText.text = "数据错误，请检查 CSV：\n" + message;
            }
            Debug.LogError("[CardNarrator] " + message);
        }
    }
}

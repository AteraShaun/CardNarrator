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
        public PocketWatch Watch;
        public PileReveal Reveal;
        public Text ErrorText;
        public SubtitlePresenter Subtitle;
        public DescriptionPresenter Description;
        public AudioService Audio;
        public Sprite CardFrame;
        public Sprite[] Icons = System.Array.Empty<Sprite>();

        public bool InputEnabled { get; private set; } = true;

        // 桌面范围为 Game 场景中 3000×2000 世界画布的一半。
        static readonly Vector2 TableHalf = new Vector2(1500f, 1000f);
        // 配方命中提示：金色脉冲颜色与时长
        static readonly Color MatchPulseColor = new Color(1f, 0.84f, 0.35f);
        const float MatchPulseDuration = 1.2f;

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

            // 效果注册表：CSV 里的类型字符串在这里映射到具体效果类
            var registry = new EffectRegistry();
            registry.Register("subtitle", new SubtitleEffect());
            registry.Register("sound", new SoundEffect());
            registry.Register("death", new DeathEffect());
            registry.Register("victory", new VictoryEffect());

            _turnManager = new TurnManager(_board, _db.Recipes, _db.Hazards, new UnityRandomAdapter(), registry);
            // 三个 sink 把"效果要做什么"接到真实实现：弹字幕、播音效、切结局
            _turnManager.Context.SubtitleSink = (text, _) => { if (Subtitle != null) Subtitle.Show(text); };
            _turnManager.Context.SoundSink = file => { if (Audio != null) Audio.Play(file); };
            _turnManager.Context.EndingSink = OnEnding;

            // "继续"读档；否则按初始配置摆好固定开局
            var data = SceneTransfer.ContinueFromSave ? _save.Load() : null;
            if (data != null)
            {
                _turnManager.SetTurnNumber(data.turnNumber);
                _turnManager.RunState.Restore(data.firedRecipes);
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
            // 开局和读档一次摆好。回合中配方和事件会连续改动同一堆，只画最终结果。
            _board.Changed += OnBoardChanged;
            RefreshViews();
            Watch.SetHour(_turnManager.TurnNumber);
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
            yield return new WaitForSecondsRealtime(1.4f);
            SceneTransfer.EndingId = endingId;
            SceneManager.LoadScene("End");
        }

        IEnumerator EndTurnRoutine()
        {
            if (!InputEnabled || _endingFired) yield break;
            // 结算期间锁输入，防止玩家在模型变化中途继续拖牌
            InputEnabled = false;
            TurnButton.interactable = false;
            if (Description != null) Description.Hide();
            Reveal.Capture(_board.Piles);
            int hour = _turnManager.TurnNumber;
            _turnManager.EndTurn();
            if (_refreshPending)
            {
                RefreshViews();
                Reveal.PlayRecipeOutputs(_board.Piles, _pileViews);
            }
            // 即使本轮触发结局，也让两根指针走完，和烟雾同时播放。
            var ticking = StartCoroutine(Watch.Advance(hour));
            // 结局路径由 OnEnding 自行锁输入、删档并延时切场景
            if (_endingFired) yield break;
            TurnText.text = "回合 " + _turnManager.TurnNumber;
            // 回合结束自动存档（牌堆构成与位置、回合数）
            var data = new SaveData { turnNumber = _turnManager.TurnNumber };
            data.firedRecipes = _turnManager.RunState.Snapshot();
            foreach (var pile in _board.Piles)
                data.piles.Add(new PileState(pile.Cards));
            _save.Save(data);
            yield return ticking;
            TurnButton.interactable = true;
            InputEnabled = true;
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
                {
                    // 动作前捕获目标堆引用；MoveStack 后由 Changed 同步刷新视图
                    var target = _board.GetPile(decision.TargetPile);
                    _board.MoveStack(view.PileIndex, view.CardIndex, decision.TargetPile);
                    HighlightPile(target);
                    break;
                }
                case DropAction.NewPile:
                {
                    var source = _board.GetPile(view.PileIndex);
                    bool wholePile = view.CardIndex == 0;
                    _board.MoveStackToNewPile(view.PileIndex, view.CardIndex, decision.Anchor);
                    // 整堆平移仍是原堆；拆堆则是新追加的末位堆
                    var target = wholePile ? source : _board.Piles[_board.Piles.Count - 1];
                    HighlightPile(target);
                    break;
                }
                default:
                    RefreshViews(); // 弹回原位（模型未变，刷新即还原）
                    break;
            }
        }

        // 玩家刚形成的目标堆命中配方时，整堆做一次金色脉冲
        void HighlightPile(Pile pile)
        {
            if (pile == null) return;
            int index = -1;
            for (int i = 0; i < _board.Piles.Count; i++)
                if (ReferenceEquals(_board.Piles[i], pile)) { index = i; break; }
            if (index < 0) return;
            if (!RecipeResolver.MatchesAny(pile, _db.Recipes, _turnManager.RunState)) return;
            foreach (var v in _pileViews[index])
                v.Pulse(MatchPulseColor, MatchPulseDuration);
        }

        bool _refreshPending;

        void OnBoardChanged()
        {
            if (_turnManager.Resolving) _refreshPending = true;
            else RefreshViews();
        }

        void RefreshViews()
        {
            _refreshPending = false;
            Reveal.Clear();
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

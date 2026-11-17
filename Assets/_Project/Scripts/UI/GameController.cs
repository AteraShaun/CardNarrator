using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CardNarrator.Core;

namespace CardNarrator.UI
{
    public class GameController : MonoBehaviour
    {
        public TextAsset CardsCsv;
        public TextAsset RecipesCsv;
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

        const float DropThreshold = 150f;

        GameDatabase _db;
        Board _board;
        TurnManager _turnManager;
        SaveManager _save;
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
            try
            {
                _db = GameDatabase.Load(
                    CardsCsv != null ? CardsCsv.text : "",
                    RecipesCsv != null ? RecipesCsv.text : "",
                    InitialCsv != null ? InitialCsv.text : "",
                    EndingsCsv != null ? EndingsCsv.text : "");
            }
            catch (ImportException ex)
            {
                Fail(ex.Message);
                return;
            }

            _board = new Board();
            _board.Changed += RefreshViews;

            var registry = new EffectRegistry();
            registry.Register("subtitle", new SubtitleEffect());
            registry.Register("sound", new SoundEffect());
            registry.Register("death", new DeathEffect());
            registry.Register("victory", new VictoryEffect());

            _turnManager = new TurnManager(_board, _db.Recipes, new UnityRandomAdapter(), registry);
            _turnManager.Context.SubtitleSink = text => { if (Subtitle != null) Subtitle.Show(text); };
            _turnManager.Context.SoundSink = file => { if (Audio != null) Audio.Play(file); };
            _turnManager.Context.EndingSink = OnEnding;

            if (SceneTransfer.ContinueFromSave && _save.Exists)
            {
                var data = _save.Load();
                _turnManager.SetTurnNumber(data.turnNumber);
                var piles = new List<Pile>();
                foreach (var ps in data.piles)
                    piles.Add(new Pile(new Vector2(ps.x, ps.y), ps.ids));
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
            RefreshViews();
            TurnButton.onClick.AddListener(() => StartCoroutine(EndTurnRoutine()));
            TurnText.text = "回合 " + _turnManager.TurnNumber;
            if (Description != null) Description.Hide();
        }

        void OnEnding(string endingId)
        {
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
            InputEnabled = false;
            if (Description != null) Description.Hide();
            _turnManager.EndTurn();
            foreach (var ev in _turnManager.LastEvents)
            {
                if (_endingFired) yield break;
                yield return new WaitForSeconds(0.35f);
            }
            if (!_endingFired)
            {
                TurnText.text = "回合 " + _turnManager.TurnNumber;
                var data = new SaveData { turnNumber = _turnManager.TurnNumber };
                foreach (var pile in _board.Piles)
                    data.piles.Add(new PileState(pile.Position, pile.CardIds));
                _save.Save(data);
                InputEnabled = true;
            }
        }

        public void OnCardDropped(CardView view, Vector2 localPosition)
        {
            if (!InputEnabled) return;
            int target = -1;
            float best = DropThreshold;
            for (int i = 0; i < _board.Piles.Count; i++)
            {
                if (i == view.PileIndex) continue;
                float d = Vector2.Distance(_board.Piles[i].Position, localPosition);
                if (d < best) { best = d; target = i; }
            }
            if (target >= 0) _board.MoveTopCard(view.PileIndex, target);
            else RefreshViews();
        }

        void RefreshViews()
        {
            if (CardRoot == null) return;
            for (int i = CardRoot.childCount - 1; i >= 0; i--)
                Destroy(CardRoot.GetChild(i).gameObject);
            for (int p = 0; p < _board.Piles.Count; p++)
                for (int c = 0; c < _board.Piles[p].CardIds.Count; c++)
                    CardView.Build(CardRoot, _db.GetCard(_board.Piles[p].CardIds[c]), _board, p, c, this);
        }

        public void ShowDescription(CardData card, Vector2 position)
        {
            if (Description != null) Description.Show(card, position);
        }

        void Fail(string message)
        {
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

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    public class Pile
    {
        public Vector2 Position;
        public readonly List<int> CardIds = new List<int>();

        public Pile() { }

        public Pile(Vector2 position, IEnumerable<int> ids)
        {
            Position = position;
            CardIds.AddRange(ids);
        }

        public bool MatchesRecipe(RecipeData recipe)
        {
            if (CardIds.Count != recipe.Inputs.Count) return false;
            var a = new List<int>(CardIds);
            a.Sort();
            var b = new List<int>(recipe.Inputs);
            b.Sort();
            for (int i = 0; i < a.Count; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }

    public static class PileLayout
    {
        public const float NameStripHeight = 54f;

        public static Vector2 GetCardPosition(Pile pile, int index)
            => pile.Position + new Vector2(0f, -index * NameStripHeight);
    }

    public class Board
    {
        readonly List<Pile> _piles = new List<Pile>();
        public IReadOnlyList<Pile> Piles => _piles;
        public event Action Changed;

        public Pile GetPile(int index) => _piles[index];

        public int AddPile(Pile pile)
        {
            _piles.Add(pile);
            Changed?.Invoke();
            return _piles.Count - 1;
        }

        public void AddPilesSilently(IEnumerable<Pile> piles)
        {
            _piles.AddRange(piles);
        }

        public bool MoveTopCard(int fromPile, int toPile)
        {
            if (fromPile == toPile || fromPile < 0 || toPile < 0 ||
                fromPile >= _piles.Count || toPile >= _piles.Count) return false;
            var src = _piles[fromPile];
            if (src.CardIds.Count == 0) return false;
            var card = src.CardIds[src.CardIds.Count - 1];
            src.CardIds.RemoveAt(src.CardIds.Count - 1);
            _piles[toPile].CardIds.Add(card);
            if (src.CardIds.Count == 0) _piles.RemoveAt(fromPile);
            Changed?.Invoke();
            return true;
        }

        public void ConsumePile(int index)
        {
            _piles.RemoveAt(index);
            Changed?.Invoke();
        }

        public void SpawnStackAt(Vector2 position, IReadOnlyList<int> ids)
        {
            if (ids == null || ids.Count == 0) return;
            _piles.Add(new Pile(position, ids));
            Changed?.Invoke();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    // 模型层：牌堆与棋盘。
    // 卡牌在模型里是 PileCard（id + 自己存储的位置），视图层只负责渲染、不保存任何游戏状态。
    public struct PileCard
    {
        public int Id;
        public Vector2 Position;

        public PileCard(int id, Vector2 position)
        {
            Id = id;
            Position = position;
        }
    }

    public class Pile
    {
        // 从"先放的卡"到"后叠上的卡"：Cards[0] 是扇面最上方那张（整堆位置即它的位置），
        // 最后一张是堆顶——新卡堆叠与落点吸附都以堆顶卡为准。
        public readonly List<PileCard> Cards = new List<PileCard>();

        public Pile() { }

        public Pile(Vector2 anchor, IEnumerable<int> ids)
        {
            // 首张卡落在锚点，之后的每张向下错开一个名字条高度
            foreach (var id in ids)
                Cards.Add(new PileCard(id, anchor + new Vector2(0f, -Cards.Count * PileLayout.NameStripHeight)));
        }

        // 只关心 id 序列的便捷属性（配方匹配、测试断言用）
        public List<int> Ids
        {
            get
            {
                var ids = new List<int>(Cards.Count);
                foreach (var c in Cards) ids.Add(c.Id);
                return ids;
            }
        }

        // 整堆位置 = 第一张卡的位置（配方产出落点等）
        public Vector2 Position => Cards.Count > 0 ? Cards[0].Position : Vector2.zero;

        // 堆顶卡位置：入堆续扇与落点吸附都以它为准
        public Vector2 TopPosition => Cards[Cards.Count - 1].Position;

        public bool MatchesRecipe(RecipeData recipe)
        {
            if (Cards.Count != recipe.Inputs.Count) return false;
            var a = Ids;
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
        // 堆叠时每低一张卡 y 轴下移一个"名字条"高度，露出卡顶的名字（扑克牌式）
        public const float NameStripHeight = 54f;

        // 从锚点向下扇开 count 张卡的位置
        public static List<Vector2> FanPositions(Vector2 anchor, int count)
        {
            var list = new List<Vector2>(count);
            for (int i = 0; i < count; i++)
                list.Add(anchor + new Vector2(0f, -i * NameStripHeight));
            return list;
        }
    }

    public class Board
    {
        readonly List<Pile> _piles = new List<Pile>();
        public IReadOnlyList<Pile> Piles => _piles;
        // 模型一变就广播；视图层靠它整屏刷新（demo 规模小，全量重建最简单可靠）
        public event Action Changed;

        public Pile GetPile(int index) => _piles[index];

        public Vector2 GetTopPosition(int index) => _piles[index].TopPosition;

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

        // 把 fromIndex 起的子组（含它自己，即"叠在它上面的牌"）整段叠到目标堆顶：
        // 每张按目标堆顶卡位置继续向下扇开；源堆空了就整个删掉
        public bool MoveStack(int fromPile, int fromIndex, int toPile)
        {
            if (fromPile == toPile || fromPile < 0 || toPile < 0 ||
                fromPile >= _piles.Count || toPile >= _piles.Count) return false;
            var src = _piles[fromPile];
            var dst = _piles[toPile];
            if (fromIndex < 0 || fromIndex >= src.Cards.Count) return false;
            var group = src.Cards.GetRange(fromIndex, src.Cards.Count - fromIndex);
            src.Cards.RemoveRange(fromIndex, src.Cards.Count - fromIndex);
            foreach (var card in group)
                dst.Cards.Add(new PileCard(card.Id, dst.TopPosition + new Vector2(0f, -PileLayout.NameStripHeight)));
            if (src.Cards.Count == 0) _piles.RemoveAt(fromPile);
            Changed?.Invoke();
            return true;
        }

        // 把 fromIndex 起的子组移到桌面锚点：整堆移动时原地平移；
        // 拆堆时另立新堆，组内相对位置保持不变
        public void MoveStackToNewPile(int fromPile, int fromIndex, Vector2 anchor)
        {
            if (fromPile < 0 || fromPile >= _piles.Count) return;
            var src = _piles[fromPile];
            if (fromIndex < 0 || fromIndex >= src.Cards.Count) return;
            if (fromIndex == 0)
            {
                var delta = anchor - src.Cards[0].Position;
                for (int i = 0; i < src.Cards.Count; i++)
                {
                    var c = src.Cards[i];
                    c.Position += delta;
                    src.Cards[i] = c;
                }
            }
            else
            {
                var group = src.Cards.GetRange(fromIndex, src.Cards.Count - fromIndex);
                src.Cards.RemoveRange(fromIndex, src.Cards.Count - fromIndex);
                var delta = anchor - group[0].Position;
                var pile = new Pile();
                foreach (var card in group)
                    pile.Cards.Add(new PileCard(card.Id, card.Position + delta));
                _piles.Add(pile);
            }
            Changed?.Invoke();
        }

        public void ConsumePile(int index)
        {
            // 配方结算成功时整堆消耗
            _piles.RemoveAt(index);
            Changed?.Invoke();
        }

        // 按对象引用移除牌堆：多决议结算时不依赖会随删除前移的索引
        public bool RemovePile(Pile pile)
        {
            if (pile == null || !_piles.Remove(pile)) return false;
            Changed?.Invoke();
            return true;
        }

        // hazard 用：从指定堆移除一张指定卡，堆空则删除整堆
        public bool RemoveCardFromPile(Pile pile, int cardId)
        {
            if (pile == null) return false;
            int index = -1;
            for (int i = 0; i < pile.Cards.Count; i++)
                if (pile.Cards[i].Id == cardId) { index = i; break; }
            if (index < 0) return false;
            pile.Cards.RemoveAt(index);
            if (pile.Cards.Count == 0) _piles.Remove(pile);
            Changed?.Invoke();
            return true;
        }

        // hazard 用：从 origin 开始把整堆重新扇开——产出卡在前、剩余卡紧接其后，
        // 相邻卡间距恒为 NameStripHeight，保证多次触发也不会拉大间距。
        // 若该堆因 consume 被清空移除，先放回桌面。
        public void StackOntoPileTop(Pile pile, IReadOnlyList<int> ids, Vector2 origin)
        {
            if (pile == null || ids == null || ids.Count == 0) return;
            if (!_piles.Contains(pile)) _piles.Add(pile);
            var remaining = new List<PileCard>(pile.Cards);
            pile.Cards.Clear();
            for (int k = 0; k < ids.Count; k++)
                pile.Cards.Add(new PileCard(ids[k], origin + new Vector2(0f, -PileLayout.NameStripHeight * k)));
            for (int j = 0; j < remaining.Count; j++)
            {
                pile.Cards.Add(new PileCard(
                    remaining[j].Id,
                    origin + new Vector2(0f, -PileLayout.NameStripHeight * (ids.Count + j))));
            }
            Changed?.Invoke();
        }

        public void SpawnStackAt(Vector2 position, IReadOnlyList<int> ids)
        {
            // 配方产出在原牌堆位置扇开生成一个新堆
            if (ids == null || ids.Count == 0) return;
            _piles.Add(new Pile(position, ids));
            Changed?.Invoke();
        }
    }
}

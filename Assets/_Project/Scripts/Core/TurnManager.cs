using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    public enum TurnEventType { Failed, Consumed, Spawned, Effect }

    public struct TurnEvent
    {
        public TurnEventType Type;
        public int PileIndex;
        public List<int> SpawnedIds;
        public EffectSpec Effect;
    }

    public class TurnManager
    {
        public Board Board { get; }
        public IReadOnlyList<RecipeData> Recipes { get; }
        public IReadOnlyList<HazardData> Hazards { get; }
        public EffectContext Context { get; }
        public int TurnNumber { get; private set; } = 1;
        public bool Resolving { get; private set; }
        public List<TurnEvent> LastEvents { get; } = new List<TurnEvent>();

        readonly IRandom _random;
        readonly IEffectRegistry _effects;

        public TurnManager(
            Board board, IReadOnlyList<RecipeData> recipes, IReadOnlyList<HazardData> hazards,
            IRandom random, IEffectRegistry effects)
        {
            Board = board;
            Recipes = recipes;
            Hazards = hazards;
            _random = random;
            _effects = effects;
            Context = new EffectContext { Board = board };
        }

        public void SetTurnNumber(int value) => TurnNumber = value;

        public void EndTurn()
        {
            if (Resolving) return;
            Resolving = true;
            LastEvents.Clear();
            // 1. 对当前桌面一次性决议——本回合产出的新卡不会再次参与匹配
            var resolutions = RecipeResolver.Resolve(Board.Piles, Recipes, _random);
            foreach (var res in resolutions)
            {
                // 按对象引用取堆：更早的决议会消耗牌堆导致索引前移，引用不受影响
                var pile = res.Pile;
                // 2. 每个决议独立掷骰；失败则牌堆原样保留，下回合还能再试
                bool success = _random.Range(0, 100) < res.Recipe.Probability;
                if (!success)
                {
                    LastEvents.Add(new TurnEvent { Type = TurnEventType.Failed, PileIndex = res.PileIndex });
                    continue;
                }
                // 3. 成功：消耗原堆 → 在原位置生成输出堆 → 依次触发效果
                LastEvents.Add(new TurnEvent { Type = TurnEventType.Consumed, PileIndex = res.PileIndex });
                Board.RemovePile(res.Pile);
                if (res.Recipe.Outputs.Count > 0)
                {
                    Board.SpawnStackAt(pile.Position, res.Recipe.Outputs);
                    LastEvents.Add(new TurnEvent
                    {
                        Type = TurnEventType.Spawned,
                        SpawnedIds = new List<int>(res.Recipe.Outputs)
                    });
                }
                // 记录触发位置：字幕等效果可以围绕被消耗的牌堆显示
                Context.EffectOrigin = pile.Position;
                foreach (var spec in res.Recipe.Effects)
                {
                    _effects.Resolve(spec.Type).Execute(Context, spec);
                    LastEvents.Add(new TurnEvent { Type = TurnEventType.Effect, Effect = spec });
                }
            }
            // 4. hazard 遍：先决议后执行，同样基于结算前快照、单轮不连锁
            var triggers = HazardResolver.Resolve(Board.Piles, Hazards, _random);
            foreach (var t in triggers)
            {
                if (t.Hazard.ConsumeOne)
                {
                    Board.RemoveCardFromPile(t.TargetPile, t.Hazard.CardId);
                    LastEvents.Add(new TurnEvent { Type = TurnEventType.Consumed, PileIndex = -1 });
                }
                if (t.Hazard.Outputs.Count > 0)
                {
                    // 产出插回堆顶：机会回到锚点、真相紧随其后，堆不漂移
                    Board.StackOntoPileTop(t.TargetPile, t.Hazard.Outputs, t.Origin);
                    LastEvents.Add(new TurnEvent
                    {
                        Type = TurnEventType.Spawned,
                        SpawnedIds = new List<int>(t.Hazard.Outputs)
                    });
                }
                Context.EffectOrigin = t.Origin;
                foreach (var spec in t.Hazard.Effects)
                {
                    _effects.Resolve(spec.Type).Execute(Context, spec);
                    LastEvents.Add(new TurnEvent { Type = TurnEventType.Effect, Effect = spec });
                }
            }
            TurnNumber++;
            Resolving = false;
        }
    }
}

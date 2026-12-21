using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    public enum TurnEventType { Consumed = 1, Spawned, Effect }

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
        public RecipeRunState RunState { get; }
        public EffectContext Context { get; }
        public int TurnNumber { get; private set; } = 1;
        public bool Resolving { get; private set; }
        public List<TurnEvent> LastEvents { get; } = new List<TurnEvent>();

        readonly IRandom _random;
        readonly IEffectRegistry _effects;

        public TurnManager(
            Board board, IReadOnlyList<RecipeData> recipes, IReadOnlyList<HazardData> hazards,
            IRandom random, IEffectRegistry effects, RecipeRunState runState = null)
        {
            Board = board;
            Recipes = recipes;
            Hazards = hazards;
            RunState = runState ?? new RecipeRunState();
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
            var resolutions = RecipeResolver.Resolve(Board.Piles, Recipes, _random, RunState);
            foreach (var res in resolutions)
            {
                // 同回合多个牌堆命中同一条 once 配方：按决议顺序先到先得，后续跳过
                if (RunState.IsSpent(res.Recipe)) continue;
                // 按对象引用取堆：更早的决议会消耗牌堆导致索引前移，引用不受影响
                var pile = res.Pile;
                // 2. 选中即触发：概率在匹配阶段已作为选择权重，这里不再二次掷骰。
                //    消耗原堆 → 在原位置生成输出堆 → 依次触发效果
                RunState.Mark(res.Recipe);
                LastEvents.Add(new TurnEvent { Type = TurnEventType.Consumed, PileIndex = res.PileIndex });
                Board.RemovePile(pile);
                if (res.Recipe.Outputs.Count > 0)
                {
                    Board.SpawnStackAt(pile.Position, res.Recipe.Outputs);
                    RecordSpawn(res.Recipe.Outputs);
                }
                ExecuteEffects(res.Recipe.Effects, pile.Position);
            }
            // 3. hazard 遍：先决议后执行，同样基于结算前快照、单轮不连锁
            var triggers = HazardResolver.Resolve(Board.Piles, Hazards, _random);
            foreach (var t in triggers)
            {
                if (t.Hazard.Action == HazardAction.RemoveExtra)
                {
                    RemoveExtras(t.Hazard.CardId, t.Removals);
                    continue;
                }

                int? consumeId = t.Hazard.ConsumeOne ? t.Hazard.CardId : (int?)null;
                if (t.Hazard.Outputs.Count > 0)
                    Board.StackOntoPileTop(t.TargetPile, t.Hazard.Outputs, t.Origin, consumeId);
                else if (consumeId.HasValue)
                    Board.RemoveCardFromPile(t.TargetPile, consumeId.Value);

                if (consumeId.HasValue)
                    LastEvents.Add(new TurnEvent { Type = TurnEventType.Consumed, PileIndex = -1 });
                if (t.Hazard.Outputs.Count > 0) RecordSpawn(t.Hazard.Outputs);
                ExecuteEffects(t.Hazard.Effects, t.Origin);
            }
            // 本轮事件可能产生新的重复卡，需要基于更新后的桌面重新计算。
            foreach (var plan in HazardResolver.ResolveRemoveExtra(Board.Piles, Hazards))
                RemoveExtras(plan.CardId, plan.Removals);

            TurnNumber++;
            Resolving = false;
        }

        void RecordSpawn(List<int> ids)
        {
            LastEvents.Add(new TurnEvent { Type = TurnEventType.Spawned, SpawnedIds = new List<int>(ids) });
        }

        void ExecuteEffects(List<EffectSpec> effects, Vector2 origin)
        {
            Context.EffectOrigin = origin;
            foreach (var spec in effects)
            {
                _effects.Resolve(spec.Type).Execute(Context, spec);
                LastEvents.Add(new TurnEvent { Type = TurnEventType.Effect, Effect = spec });
            }
        }

        void RemoveExtras(int cardId, List<HazardRemoval> removals)
        {
            foreach (var removal in removals)
            {
                Board.RemoveCardsFromPile(removal.Pile, cardId, removal.Count);
                LastEvents.Add(new TurnEvent { Type = TurnEventType.Consumed, PileIndex = -1 });
            }
        }
    }
}

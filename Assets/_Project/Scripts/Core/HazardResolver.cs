using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    // 触发项：命中一条 hazard 规则后的待执行信息。
    // 与配方决议同模式：先基于结算前的桌面快照一次性生成，再由 TurnManager 顺序执行。
    public class HazardTrigger
    {
        public HazardData Hazard;
        public Pile TargetPile;   // 移除/产出定位的目标堆（global 规则取首个含触发卡的堆）
        public Vector2 Origin;    // 触发位置（供产出落点与字幕定位）
        public List<HazardRemoval> Removals; // remove_extra 动作：需要移除的副本清单
    }

    public class HazardRemoval
    {
        public Pile Pile;
        public int Count;
    }

    public class RemoveExtraPlan
    {
        public int CardId;
        public List<HazardRemoval> Removals;
    }

    public static class HazardResolver
    {
        public static List<HazardTrigger> Resolve(
            IReadOnlyList<Pile> piles, IReadOnlyList<HazardData> hazards, IRandom random)
        {
            var triggers = new List<HazardTrigger>();
            foreach (var hazard in hazards)
            {
                if (hazard.Action == HazardAction.RemoveExtra)
                {
                    // 全场唯一：总数达到阈值时保留最早出现的一张，移除其余
                    var removals = ComputeRemovals(piles, hazard);
                    if (removals.Count == 0) continue;
                    triggers.Add(new HazardTrigger
                    {
                        Hazard = hazard,
                        Removals = removals,
                        Origin = Vector2.zero
                    });
                    continue;
                }
                if (hazard.Scope == HazardScope.Pile)
                {
                    // 逐堆独立掷骰
                    foreach (var pile in piles)
                    {
                        if (CountIn(pile, hazard.CardId) < hazard.Threshold) continue;
                        if (!Roll(random, hazard.Probability)) continue;
                        triggers.Add(new HazardTrigger
                        {
                            Hazard = hazard,
                            TargetPile = pile,
                            Origin = pile.Position
                        });
                    }
                }
                else
                {
                    // 全场合计、只掷一次，目标堆取首个含触发卡的堆
                    Pile first = null;
                    int total = 0;
                    foreach (var pile in piles)
                    {
                        int n = CountIn(pile, hazard.CardId);
                        if (n > 0 && first == null) first = pile;
                        total += n;
                    }
                    if (total < hazard.Threshold) continue;
                    if (!Roll(random, hazard.Probability)) continue;
                    triggers.Add(new HazardTrigger
                    {
                        Hazard = hazard,
                        TargetPile = first,
                        Origin = first != null ? first.Position : Vector2.zero
                    });
                }
            }
            return triggers;
        }

        // 唯一性清扫：基于当前棋盘重算所有 remove_extra 规则。
        // 用于 hazard 执行之后再收敛一遍（执行期间可能新造出重复的唯一卡）
        public static List<RemoveExtraPlan> ResolveRemoveExtra(
            IReadOnlyList<Pile> piles, IReadOnlyList<HazardData> hazards)
        {
            var plans = new List<RemoveExtraPlan>();
            foreach (var hazard in hazards)
            {
                if (hazard.Action != HazardAction.RemoveExtra) continue;
                var removals = ComputeRemovals(piles, hazard);
                if (removals.Count > 0)
                    plans.Add(new RemoveExtraPlan { CardId = hazard.CardId, Removals = removals });
            }
            return plans;
        }

        static List<HazardRemoval> ComputeRemovals(IReadOnlyList<Pile> piles, HazardData hazard)
        {
            int total = 0;
            foreach (var p in piles) total += CountIn(p, hazard.CardId);
            if (total < hazard.Threshold) return new List<HazardRemoval>();
            var removals = new List<HazardRemoval>();
            bool kept = false;
            foreach (var p in piles)
            {
                int n = CountIn(p, hazard.CardId);
                int remove = kept ? n : (n > 0 ? n - 1 : 0);
                if (n > 0) kept = true;
                if (remove > 0)
                    removals.Add(new HazardRemoval { Pile = p, Count = remove });
            }
            return removals;
        }

        static int CountIn(Pile pile, int cardId)
        {
            int n = 0;
            foreach (var c in pile.Cards)
                if (c.Id == cardId) n++;
            return n;
        }

        static bool Roll(IRandom random, int probability)
            => random.Range(0, 100) < probability;
    }
}

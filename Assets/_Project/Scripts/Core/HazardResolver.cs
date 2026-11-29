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
    }

    public static class HazardResolver
    {
        public static List<HazardTrigger> Resolve(
            IReadOnlyList<Pile> piles, IReadOnlyList<HazardData> hazards, IRandom random)
        {
            var triggers = new List<HazardTrigger>();
            foreach (var hazard in hazards)
            {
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

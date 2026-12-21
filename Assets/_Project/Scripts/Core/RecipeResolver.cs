using System.Collections.Generic;

namespace CardNarrator.Core
{
    // 随机源抽象：游戏里用 UnityRandomAdapter，测试注入固定序列可重复验证
    public interface IRandom
    {
        int Range(int minInclusive, int maxExclusive);
    }

    public class UnityRandomAdapter : IRandom
    {
        public int Range(int minInclusive, int maxExclusive)
            => UnityEngine.Random.Range(minInclusive, maxExclusive);
    }

    public class Resolution
    {
        // 结算期间牌堆索引会随消耗前移，因此决议持有对象引用，PileIndex 仅作记录
        public Pile Pile;
        public int PileIndex;
        public RecipeData Recipe;
    }

    public static class RecipeResolver
    {
        // UI 提示和回合结算使用同一条匹配规则。
        static bool Matches(Pile pile, RecipeData recipe, RecipeRunState state)
            => (state == null || !state.IsSpent(recipe)) && pile.MatchesRecipe(recipe);

        public static bool MatchesAny(Pile pile, IReadOnlyList<RecipeData> recipes, RecipeRunState state = null)
        {
            if (pile == null) return false;
            foreach (var r in recipes)
                if (Matches(pile, r, state)) return true;
            return false;
        }

        // 一回合的"匹配决议"：找出每个牌堆命中的配方。
        // 规则：多重集完全相等（顺序无关、多一少一都不算）；
        // 同堆命中多条时，以各自触发概率为权重选一条。
        public static List<Resolution> Resolve(
            IReadOnlyList<Pile> piles, IReadOnlyList<RecipeData> recipes, IRandom random,
            RecipeRunState state = null)
        {
            var result = new List<Resolution>();
            // 决议只收集不执行：消耗与生成统一交给 TurnManager，保证单轮不连锁
            for (int i = 0; i < piles.Count; i++)
            {
                var matches = new List<RecipeData>();
                for (int j = 0; j < recipes.Count; j++)
                    if (Matches(piles[i], recipes[j], state))
                        matches.Add(recipes[j]);
                if (matches.Count == 0) continue;
                RecipeData chosen;
                if (matches.Count == 1) chosen = matches[0];
                else
                {
                    // 轮盘选择；全部概率为 0 时退化为均匀随机，避免死路
                    int total = 0;
                    foreach (var m in matches) total += m.Probability;
                    if (total <= 0)
                    {
                        chosen = matches[random.Range(0, matches.Count)];
                    }
                    else
                    {
                        int r = random.Range(0, total);
                        int acc = 0;
                        chosen = matches[0];
                        foreach (var m in matches)
                        {
                            acc += m.Probability;
                            if (r < acc) { chosen = m; break; }
                        }
                    }
                }
                result.Add(new Resolution { PileIndex = i, Recipe = chosen, Pile = piles[i] });
            }
            return result;
        }
    }
}

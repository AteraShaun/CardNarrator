using System.Collections.Generic;

namespace CardNarrator.Core
{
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
        public int PileIndex;
        public RecipeData Recipe;
    }

    public static class RecipeResolver
    {
        public static List<Resolution> Resolve(
            IReadOnlyList<Pile> piles, IReadOnlyList<RecipeData> recipes, IRandom random)
        {
            var result = new List<Resolution>();
            for (int i = 0; i < piles.Count; i++)
            {
                var matches = new List<RecipeData>();
                for (int j = 0; j < recipes.Count; j++)
                    if (piles[i].MatchesRecipe(recipes[j]))
                        matches.Add(recipes[j]);
                if (matches.Count == 0) continue;
                RecipeData chosen;
                if (matches.Count == 1) chosen = matches[0];
                else
                {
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
                result.Add(new Resolution { PileIndex = i, Recipe = chosen });
            }
            return result;
        }
    }
}

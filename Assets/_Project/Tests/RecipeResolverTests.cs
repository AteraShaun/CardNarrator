using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class RecipeResolverTests
    {
        static RecipeData R(int probability, params int[] inputs)
        {
            return new RecipeData
            {
                Inputs = new List<int>(inputs),
                Probability = probability
            };
        }

        static Board B(params int[][] piles)
        {
            var board = new Board();
            foreach (var p in piles)
                board.AddPile(new Pile(Vector2.zero, p));
            return board;
        }

        [Test]
        public void MatchesIgnoringOrder()
        {
            var board = B(new[] { 1, 0 });
            var recipes = new List<RecipeData> { R(100, 0, 1) };
            var res = RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom());
            Assert.AreEqual(1, res.Count);
            Assert.AreEqual(0, res[0].PileIndex);
        }

        [Test]
        public void SubsetAndSupersetDoNotMatch()
        {
            var recipes = new List<RecipeData> { R(100, 0, 1) };
            var superset = RecipeResolver.Resolve(B(new[] { 0, 1, 2 }).Piles, recipes, new SequenceRandom());
            var subset = RecipeResolver.Resolve(B(new[] { 0 }).Piles, recipes, new SequenceRandom());
            Assert.AreEqual(0, superset.Count);
            Assert.AreEqual(0, subset.Count);
        }

        [Test]
        public void DuplicatesMustMatchCounts()
        {
            var recipes = new List<RecipeData> { R(100, 0), R(100, 0, 0) };
            var single = RecipeResolver.Resolve(B(new[] { 0, 0 }).Piles, new List<RecipeData> { R(100, 0) }, new SequenceRandom());
            var pair = RecipeResolver.Resolve(B(new[] { 0, 0 }).Piles, recipes, new SequenceRandom());
            Assert.AreEqual(0, single.Count);
            Assert.AreEqual(1, pair.Count);
            Assert.AreEqual(2, pair[0].Recipe.Inputs.Count);
        }

        [Test]
        public void MultiplePilesResolveIndependently()
        {
            var board = B(new[] { 0 }, new[] { 0 });
            var recipes = new List<RecipeData> { R(100, 0) };
            var res = RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom());
            Assert.AreEqual(2, res.Count);
        }

        [Test]
        public void WeightedSelectionRespectsWeights()
        {
            var board = B(new[] { 0 });
            var recipes = new List<RecipeData> { R(50, 0), R(50, 0) };
            recipes[0].Outputs.Add(10);
            recipes[1].Outputs.Add(20);
            var first = RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom(0));
            var second = RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom(99));
            Assert.AreEqual(10, first[0].Recipe.Outputs[0]);
            Assert.AreEqual(20, second[0].Recipe.Outputs[0]);
        }

        [Test]
        public void ZeroTotalWeightsStillPicksOne()
        {
            var board = B(new[] { 0 });
            var recipes = new List<RecipeData> { R(0, 0), R(0, 0) };
            recipes[1].Outputs.Add(42);
            var res = RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom(1));
            Assert.AreEqual(1, res.Count);
            Assert.AreEqual(42, res[0].Recipe.Outputs[0]);
        }

        [Test]
        public void MatchesAnyReportsRecipeHit()
        {
            var pile = new Pile(Vector2.zero, new[] { 0, 1 });
            var recipes = new List<RecipeData> { R(100, 0, 1), R(100, 9) };
            Assert.IsTrue(RecipeResolver.MatchesAny(pile, recipes));
            Assert.IsFalse(RecipeResolver.MatchesAny(new Pile(Vector2.zero, new[] { 0 }), recipes));
            Assert.IsFalse(RecipeResolver.MatchesAny(null, recipes));
        }

        [Test]
        public void SpentOnceRecipeExcludedFromWeights()
        {
            var board = B(new[] { 0 });
            var recipes = new List<RecipeData> { R(90, 0), R(10, 0) };
            recipes[0].Id = "once1";
            recipes[0].Once = true;
            recipes[0].Outputs.Add(1);
            recipes[1].Outputs.Add(2);
            var state = new RecipeRunState();
            state.Mark(recipes[0]);
            // 已用掉的 once 配方被剔除后，只剩权重 10 的普通配方
            var res = RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom(), state);
            Assert.AreEqual(1, res.Count);
            Assert.AreEqual(2, res[0].Recipe.Outputs[0]);
        }

        [Test]
        public void AllOnceRecipesSpentMeansNoResolution()
        {
            var board = B(new[] { 0 });
            var recipes = new List<RecipeData> { R(100, 0) };
            recipes[0].Id = "o1";
            recipes[0].Once = true;
            var state = new RecipeRunState();
            state.Mark(recipes[0]);
            Assert.AreEqual(0, RecipeResolver.Resolve(board.Piles, recipes, new SequenceRandom(), state).Count);
        }
    }
}

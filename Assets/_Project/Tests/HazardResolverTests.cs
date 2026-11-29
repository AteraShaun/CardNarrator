using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class HazardResolverTests
    {
        static HazardData H(int cardId, HazardScope scope, int threshold, int probability)
            => new HazardData { CardId = cardId, Scope = scope, Threshold = threshold, Probability = probability };

        [Test]
        public void PileScopeRollsPerPileIndependently()
        {
            var piles = new List<Pile>
            {
                new Pile(new Vector2(10f, 0f), new[] { 3 }),
                new Pile(new Vector2(20f, 0f), new[] { 3 })
            };
            var triggers = HazardResolver.Resolve(piles,
                new List<HazardData> { H(3, HazardScope.Pile, 1, 100) }, new SequenceRandom());
            Assert.AreEqual(2, triggers.Count);
            Assert.AreSame(piles[0], triggers[0].TargetPile);
            Assert.AreSame(piles[1], triggers[1].TargetPile);
        }

        [Test]
        public void PileThresholdNotMetDoesNotTrigger()
        {
            var piles = new List<Pile> { new Pile(Vector2.zero, new[] { 3 }) };
            var triggers = HazardResolver.Resolve(piles,
                new List<HazardData> { H(3, HazardScope.Pile, 2, 100) }, new SequenceRandom());
            Assert.AreEqual(0, triggers.Count);
        }

        [Test]
        public void GlobalCountsAcrossPilesAndTargetsFirstPile()
        {
            var first = new Pile(new Vector2(100f, 0f), new[] { 9 });
            var second = new Pile(new Vector2(200f, 0f), new[] { 9, 9 });
            var piles = new List<Pile> { first, second, new Pile(Vector2.zero, new[] { 0 }) };
            var triggers = HazardResolver.Resolve(piles,
                new List<HazardData> { H(9, HazardScope.Global, 3, 100) }, new SequenceRandom());
            Assert.AreEqual(1, triggers.Count);
            Assert.AreSame(first, triggers[0].TargetPile);
        }

        [Test]
        public void GlobalBelowThresholdDoesNotTrigger()
        {
            var piles = new List<Pile>
            {
                new Pile(Vector2.zero, new[] { 9 }),
                new Pile(Vector2.zero, new[] { 9 })
            };
            var triggers = HazardResolver.Resolve(piles,
                new List<HazardData> { H(9, HazardScope.Global, 3, 100) }, new SequenceRandom());
            Assert.AreEqual(0, triggers.Count);
        }

        [Test]
        public void FailedRollDoesNotTrigger()
        {
            var piles = new List<Pile> { new Pile(Vector2.zero, new[] { 3 }) };
            var triggers = HazardResolver.Resolve(piles,
                new List<HazardData> { H(3, HazardScope.Pile, 1, 50) }, new SequenceRandom(50));
            Assert.AreEqual(0, triggers.Count);
        }
    }
}

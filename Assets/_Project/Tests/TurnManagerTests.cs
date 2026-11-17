using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class RecordingEffect : IEffect
    {
        public readonly List<EffectSpec> Specs = new List<EffectSpec>();
        public void Execute(EffectContext context, EffectSpec spec) => Specs.Add(spec);
    }

    public class FakeRegistry : IEffectRegistry
    {
        public IEffect Effect;
        public IEffect Resolve(string type) => Effect;
    }

    public class TurnManagerTests
    {
        static RecipeData R(int probability, int[] inputs, int[] outputs, params EffectSpec[] effects)
        {
            return new RecipeData
            {
                Inputs = new List<int>(inputs),
                Outputs = new List<int>(outputs),
                Probability = probability,
                Effects = new List<EffectSpec>(effects)
            };
        }

        static (TurnManager manager, List<string> subtitles, List<string> endings) Make(
            Board board, RecipeData recipe, IRandom random, IEffect effect)
        {
            var registry = new FakeRegistry { Effect = effect };
            var manager = new TurnManager(board, new List<RecipeData> { recipe }, random, registry);
            var subtitles = new List<string>();
            var endings = new List<string>();
            manager.Context.SubtitleSink = subtitles.Add;
            manager.Context.EndingSink = endings.Add;
            return (manager, subtitles, endings);
        }

        [Test]
        public void SuccessConsumesSpawnsAndFiresEffects()
        {
            var board = new Board();
            board.AddPile(new Pile(new Vector2(10f, 20f), new[] { 0 }));
            var spec = new EffectSpec { Type = "subtitle", Parameter = "hello" };
            var (manager, subtitles, _) = Make(board, R(100, new[] { 0 }, new[] { 1, 2 }, spec), new SequenceRandom(0), new SubtitleEffect());
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new[] { 1, 2 }, board.Piles[0].CardIds);
            Assert.AreEqual(new Vector2(10f, 20f), board.Piles[0].Position);
            Assert.AreEqual(2, manager.TurnNumber);
            Assert.AreEqual(3, manager.LastEvents.Count);
            Assert.AreEqual(TurnEventType.Consumed, manager.LastEvents[0].Type);
            Assert.AreEqual(TurnEventType.Spawned, manager.LastEvents[1].Type);
            Assert.AreEqual(TurnEventType.Effect, manager.LastEvents[2].Type);
            CollectionAssert.AreEqual(new[] { "hello" }, subtitles);
        }

        [Test]
        public void FailureKeepsPileIntact()
        {
            var board = new Board();
            board.AddPile(new Pile(new Vector2(3f, 4f), new[] { 7 }));
            var (manager, _, _) = Make(board, R(10, new[] { 7 }, new int[0]), new SequenceRandom(50), new SubtitleEffect());
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new[] { 7 }, board.Piles[0].CardIds);
            Assert.AreEqual(1, manager.LastEvents.Count);
            Assert.AreEqual(TurnEventType.Failed, manager.LastEvents[0].Type);
            Assert.AreEqual(2, manager.TurnNumber);
        }

        [Test]
        public void SinglePassNoChainReaction()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            var (manager, _, _) = Make(board, R(100, new[] { 0 }, new[] { 0 }), new SequenceRandom(0), new RecordingEffect());
            manager.EndTurn();
            int consumed = 0;
            foreach (var ev in manager.LastEvents)
                if (ev.Type == TurnEventType.Consumed) consumed++;
            Assert.AreEqual(1, consumed);
            Assert.AreEqual(1, board.Piles.Count);
        }

        [Test]
        public void DeathAndVictoryRouteToEndingSink()
        {
            foreach (var type in new[] { "death", "victory" })
            {
                var board = new Board();
                board.AddPile(new Pile(Vector2.zero, new[] { 5 }));
                var spec = new EffectSpec { Type = type, Parameter = "end_" + type };
                var effect = type == "death" ? (IEffect)new DeathEffect() : new VictoryEffect();
                var (manager, _, endings) = Make(board, R(100, new[] { 5 }, new int[0], spec), new SequenceRandom(0), effect);
                manager.EndTurn();
                CollectionAssert.AreEqual(new[] { "end_" + type }, endings);
            }
        }
    }
}

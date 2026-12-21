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

        static (TurnManager manager, List<string> subtitles, List<Vector2?> origins, List<string> endings) Make(
            Board board, RecipeData recipe, IRandom random, IEffect effect,
            IReadOnlyList<HazardData> hazards = null)
        {
            var registry = new FakeRegistry { Effect = effect };
            var manager = new TurnManager(
                board, new List<RecipeData> { recipe }, hazards ?? new List<HazardData>(), random, registry);
            var subtitles = new List<string>();
            var origins = new List<Vector2?>();
            var endings = new List<string>();
            manager.Context.SubtitleSink = (text, origin) => { subtitles.Add(text); origins.Add(origin); };
            manager.Context.EndingSink = endings.Add;
            return (manager, subtitles, origins, endings);
        }

        [Test]
        public void SuccessConsumesSpawnsAndFiresEffects()
        {
            var board = new Board();
            board.AddPile(new Pile(new Vector2(10f, 20f), new[] { 0 }));
            var spec = new EffectSpec { Type = "subtitle", Parameter = "hello" };
            var (manager, subtitles, origins, _) = Make(board, R(100, new[] { 0 }, new[] { 1, 2 }, spec), new SequenceRandom(0), new SubtitleEffect());
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new[] { 1, 2 }, board.Piles[0].Ids);
            Assert.AreEqual(new Vector2(10f, 20f), board.Piles[0].Position);
            Assert.AreEqual(2, manager.TurnNumber);
            Assert.AreEqual(3, manager.LastEvents.Count);
            Assert.AreEqual(TurnEventType.Consumed, manager.LastEvents[0].Type);
            Assert.AreEqual(TurnEventType.Spawned, manager.LastEvents[1].Type);
            Assert.AreEqual(TurnEventType.Effect, manager.LastEvents[2].Type);
            CollectionAssert.AreEqual(new[] { "hello" }, subtitles);
            CollectionAssert.AreEqual(new Vector2?[] { new Vector2(10f, 20f) }, origins);
        }

        [Test]
        public void SingleMatchTriggersRegardlessOfProbability()
        {
            // 选中即触发：唯一匹配的配方即使概率只有 10 也必然生效
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 7 }));
            var (manager, _, _, _) = Make(board, R(10, new[] { 7 }, new[] { 7, 9 }),
                new SequenceRandom(), new RecordingEffect());
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 7, 9 }, board.Piles[0].Ids);
        }

        [Test]
        public void WeightedSelectionFiresImmediately()
        {
            // 同输入两条配方：概率只当权重，选中即产出，没有第二次掷骰
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            var recipes = new List<RecipeData>
            {
                R(50, new[] { 0 }, new[] { 1 }),
                R(50, new[] { 0 }, new[] { 2 })
            };
            var manager = new TurnManager(board, recipes, new List<HazardData>(),
                new SequenceRandom(0), new FakeRegistry { Effect = new RecordingEffect() });
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 1 }, board.Piles[0].Ids);
        }

        [Test]
        public void SinglePassNoChainReaction()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            var (manager, _, _, _) = Make(board, R(100, new[] { 0 }, new[] { 0 }), new SequenceRandom(0), new RecordingEffect());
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
                var (manager, _, _, endings) = Make(board, R(100, new[] { 5 }, new int[0], spec), new SequenceRandom(0), effect);
                manager.EndTurn();
                CollectionAssert.AreEqual(new[] { "end_" + type }, endings);
            }
        }

        [Test]
        public void MultipleResolutionsConsumeCorrectPilesChanceFirst()
        {
            // 复现"手枪+敌人却合出机会+真相"：机会@0 先成功、手枪敌人@1 后成功，
            // 旧实现会让第二条决议误食第一条刚生成的产出堆
            var board = new Board();
            var chance = new Pile(new Vector2(100f, 0f), new[] { 5 });
            var gunEnemy = new Pile(new Vector2(-100f, 0f), new[] { 0, 1 });
            board.AddPile(chance);
            board.AddPile(gunEnemy);
            var recipes = new List<RecipeData>
            {
                R(10, new[] { 5 }, new[] { 5, 6 }),
                R(100, new[] { 0, 1 }, new[] { 2, 3 })
            };
            var manager = new TurnManager(board, recipes, new List<HazardData>(), new SequenceRandom(0, 0),
                new FakeRegistry { Effect = new RecordingEffect() });
            manager.EndTurn();
            Assert.AreEqual(2, board.Piles.Count);
            // 机会 → 机会+真相，留在机会原位
            CollectionAssert.AreEqual(new List<int> { 5, 6 }, board.Piles[0].Ids);
            Assert.AreEqual(new Vector2(100f, 0f), board.Piles[0].Position);
            // 手枪+敌人 → 尸体+伤口，留在其原位
            CollectionAssert.AreEqual(new List<int> { 2, 3 }, board.Piles[1].Ids);
            Assert.AreEqual(new Vector2(-100f, 0f), board.Piles[1].Position);
        }

        [Test]
        public void MultipleResolutionsConsumeCorrectPilesGunEnemyFirst()
        {
            // 反序：手枪敌人@0 先成功，机会@1 后成功
            var board = new Board();
            var gunEnemy = new Pile(new Vector2(-100f, 0f), new[] { 0, 1 });
            var chance = new Pile(new Vector2(100f, 0f), new[] { 5 });
            board.AddPile(gunEnemy);
            board.AddPile(chance);
            var recipes = new List<RecipeData>
            {
                R(100, new[] { 0, 1 }, new[] { 2, 3 }),
                R(10, new[] { 5 }, new[] { 5, 6 })
            };
            var manager = new TurnManager(board, recipes, new List<HazardData>(), new SequenceRandom(0, 0),
                new FakeRegistry { Effect = new RecordingEffect() });
            manager.EndTurn();
            Assert.AreEqual(2, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 2, 3 }, board.Piles[0].Ids);
            Assert.AreEqual(new Vector2(-100f, 0f), board.Piles[0].Position);
            CollectionAssert.AreEqual(new List<int> { 5, 6 }, board.Piles[1].Ids);
            Assert.AreEqual(new Vector2(100f, 0f), board.Piles[1].Position);
        }

        static HazardData H(
            int cardId, HazardScope scope, int threshold, int probability,
            bool consume, int[] outputs, params EffectSpec[] effects)
        {
            return new HazardData
            {
                CardId = cardId,
                Scope = scope,
                Threshold = threshold,
                Probability = probability,
                ConsumeOne = consume,
                Outputs = new List<int>(outputs ?? new int[0]),
                Effects = new List<EffectSpec>(effects)
            };
        }

        [Test]
        public void HazardsRunAfterRecipesSoHealingPreventsBleeding()
        {
            // 伤口+绷带 先治愈 → hazard 遍时伤口已不存在，不再流血
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 3, 4 }));
            var recipe = R(100, new[] { 3, 4 }, new[] { 4 });
            var hazards = new List<HazardData>
            {
                H(3, HazardScope.Pile, 1, 100, true, null,
                    new EffectSpec { Type = "death", Parameter = "bleed_death" })
            };
            var (manager, _, _, endings) = Make(board, recipe, new SequenceRandom(0),
                new DeathEffect(), hazards);
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 4 }, board.Piles[0].Ids);
            Assert.AreEqual(0, endings.Count);
        }

        [Test]
        public void ChanceHazardStacksOntoTriggerPile()
        {
            var board = new Board();
            board.AddPile(new Pile(new Vector2(50f, 60f), new[] { 5, 4 })); // 机会+绷带
            var hazards = new List<HazardData>
            {
                H(5, HazardScope.Pile, 1, 100, true, new[] { 5, 6 },
                    new EffectSpec { Type = "subtitle", Parameter = "命运向你微笑。" })
            };
            var (manager, subtitles, _, _) = Make(board, R(0, new[] { 9 }, new int[0]),
                new SequenceRandom(0), new SubtitleEffect(), hazards);
            manager.EndTurn();
            // 机会被消耗后，产出插回堆顶：机会回到锚点，真相、绷带依次向下
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 5, 6, 4 }, board.Piles[0].Ids);
            Assert.AreEqual(new Vector2(50f, 60f), board.Piles[0].Cards[0].Position);    // 机会回到锚点
            Assert.AreEqual(new Vector2(50f, 6f), board.Piles[0].Cards[1].Position);     // 真相
            Assert.AreEqual(new Vector2(50f, -48f), board.Piles[0].Cards[2].Position);   // 绷带紧接其后
            CollectionAssert.AreEqual(new List<string> { "命运向你微笑。" }, subtitles);
        }

        [Test]
        public void ChanceHazardKeepsEvenSpacingAcrossTurns()
        {
            // 连续触发两次：真相应依次排布在 -54、-108，间距不拉大
            var board = new Board();
            board.AddPile(new Pile(new Vector2(50f, 60f), new[] { 5 }));
            var hazards = new List<HazardData>
            {
                H(5, HazardScope.Pile, 1, 100, true, new[] { 5, 6 },
                    new EffectSpec { Type = "subtitle", Parameter = "x" })
            };
            var (manager, _, _, _) = Make(board, R(0, new[] { 9 }, new int[0]),
                new SequenceRandom(0), new SubtitleEffect(), hazards);
            manager.EndTurn();
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 5, 6, 6 }, board.Piles[0].Ids);
            Assert.AreEqual(new Vector2(50f, 60f), board.Piles[0].Cards[0].Position);
            Assert.AreEqual(new Vector2(50f, 6f), board.Piles[0].Cards[1].Position);
            Assert.AreEqual(new Vector2(50f, -48f), board.Piles[0].Cards[2].Position);
        }

        [Test]
        public void VictoryHazardTriggersGloballyOnce()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 7 }));
            board.AddPile(new Pile(new Vector2(500f, 0f), new[] { 0 }));
            var hazards = new List<HazardData>
            {
                H(7, HazardScope.Global, 1, 100, false, null,
                    new EffectSpec { Type = "victory", Parameter = "revenge_done" })
            };
            var (manager, _, _, endings) = Make(board, R(0, new[] { 9 }, new int[0]),
                new SequenceRandom(0), new VictoryEffect(), hazards);
            manager.EndTurn();
            CollectionAssert.AreEqual(new List<string> { "revenge_done" }, endings);
            Assert.AreEqual(2, board.Piles.Count); // 胜利不修改牌堆
        }

        [Test]
        public void HazardConsumeRemovesSingleCopy()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 3, 3, 1 }));
            var hazards = new List<HazardData>
            {
                H(3, HazardScope.Pile, 1, 100, true, null)
            };
            var (manager, _, _, _) = Make(board, R(0, new[] { 9 }, new int[0]),
                new SequenceRandom(0), new RecordingEffect(), hazards);
            manager.EndTurn();
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 3, 1 }, board.Piles[0].Ids);
        }

        [Test]
        public void RemoveExtraHazardKeepsSingleCopy()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 17, 20 }));
            board.AddPile(new Pile(new Vector2(200f, 0f), new[] { 17, 17 }));
            var hazards = new List<HazardData>
            {
                H(17, HazardScope.Global, 2, 100, false, null),
                H(20, HazardScope.Global, 2, 100, false, null)
            };
            hazards[0].Action = HazardAction.RemoveExtra;
            hazards[1].Action = HazardAction.RemoveExtra;
            var (manager, _, _, _) = Make(board, R(0, new[] { 9 }, new int[0]),
                new SequenceRandom(), new RecordingEffect(), hazards);
            manager.EndTurn();
            // 17 保留 A 堆最早一张；B 堆两张 17 全移除后整堆消失；20 仅一张不动
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 17, 20 }, board.Piles[0].Ids);
        }

        [Test]
        public void OnceRecipeFiresOnlyOnceAcrossTurns()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            var recipe = R(100, new[] { 0 }, new[] { 0 });
            recipe.Id = "o1";
            recipe.Once = true;
            var (manager, _, _, _) = Make(board, recipe, new SequenceRandom(), new RecordingEffect());
            manager.EndTurn();
            Assert.AreEqual(2, manager.LastEvents.Count); // Consumed + Spawned
            manager.EndTurn();
            Assert.AreEqual(0, manager.LastEvents.Count); // 已用掉，不再结算
            Assert.AreEqual(1, board.Piles.Count);
        }

        [Test]
        public void OnceRecipeSameTurnDoubleMatchOnlyFirstFires()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            board.AddPile(new Pile(new Vector2(300f, 0f), new[] { 0 }));
            var recipe = R(100, new[] { 0 }, new[] { 1 });
            recipe.Id = "o1";
            recipe.Once = true;
            var (manager, _, _, _) = Make(board, recipe, new SequenceRandom(), new RecordingEffect());
            manager.EndTurn();
            Assert.AreEqual(2, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 0 }, board.Piles[0].Ids); // 第二个堆未触发
            CollectionAssert.AreEqual(new List<int> { 1 }, board.Piles[1].Ids); // 第一个堆产出
        }

        [Test]
        public void NonOnceRecipeFiresEveryTurn()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            var recipe = R(100, new[] { 0 }, new[] { 0 });
            var (manager, _, _, _) = Make(board, recipe, new SequenceRandom(), new RecordingEffect());
            manager.EndTurn();
            manager.EndTurn();
            Assert.AreEqual(2, manager.LastEvents.Count);
        }

        [Test]
        public void RemoveExtraSweepsCopiesCreatedByHazard()
        {
            // 机会 hazard 产出 5 27，而 27 是唯一卡：
            // 执行后的清扫应把多出的 27 在同一回合收敛掉
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 5 }));
            board.AddPile(new Pile(new Vector2(300f, 0f), new[] { 27 }));
            var hazards = new List<HazardData>
            {
                H(5, HazardScope.Pile, 1, 100, true, new[] { 5, 27 },
                    new EffectSpec { Type = "subtitle", Parameter = "x" }),
                H(27, HazardScope.Global, 2, 100, false, null)
            };
            hazards[1].Action = HazardAction.RemoveExtra;
            var (manager, _, _, _) = Make(board, R(0, new[] { 9 }, new int[0]),
                new SequenceRandom(0), new SubtitleEffect(), hazards);
            manager.EndTurn();
            // 机会堆变为 [5,27]；原 27 堆被清扫移除；本回合结束时仅一张 27
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 5, 27 }, board.Piles[0].Ids);
        }
    }
}

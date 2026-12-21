using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class BoardTests
    {
        [Test]
        public void PileCtorFansPositionsDownward()
        {
            var pile = new Pile(new Vector2(100f, 200f), new[] { 0, 1, 2 });
            Assert.AreEqual(new Vector2(100f, 200f), pile.Cards[0].Position);
            Assert.AreEqual(new Vector2(100f, 146f), pile.Cards[1].Position);
            Assert.AreEqual(new Vector2(100f, 92f), pile.Cards[2].Position);
            CollectionAssert.AreEqual(new List<int> { 0, 1, 2 }, pile.Ids);
        }

        [Test]
        public void MoveStackAppendsGroupBelowTargetTopAndRemovesEmptySource()
        {
            var board = new Board();
            board.AddPile(new Pile(new Vector2(0f, 100f), new[] { 0 }));
            board.AddPile(new Pile(Vector2.zero, new[] { 1 }));
            Assert.IsTrue(board.MoveStack(1, 0, 0));
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 0, 1 }, board.Piles[0].Ids);
            Assert.AreEqual(new Vector2(0f, 100f), board.Piles[0].Cards[0].Position);
            Assert.AreEqual(new Vector2(0f, 46f), board.Piles[0].Cards[1].Position);
        }

        [Test]
        public void MoveStackSplitsAtIndex()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0, 1, 2 }));
            board.AddPile(new Pile(new Vector2(500f, 0f), new[] { 3 }));
            Assert.IsTrue(board.MoveStack(0, 1, 1)); // 拖 1，带上叠在它上面的 2
            CollectionAssert.AreEqual(new List<int> { 0 }, board.Piles[0].Ids);
            CollectionAssert.AreEqual(new List<int> { 3, 1, 2 }, board.Piles[1].Ids);
            Assert.AreEqual(new Vector2(500f, -54f), board.Piles[1].Cards[1].Position);
            Assert.AreEqual(new Vector2(500f, -108f), board.Piles[1].Cards[2].Position);
        }

        [Test]
        public void MoveStackRejectsSamePile()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0, 1 }));
            Assert.IsFalse(board.MoveStack(0, 0, 0));
        }

        [Test]
        public void MoveStackToNewPileSplitsAndKeepsRelativeOffsets()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0, 1, 2 })); // 位置 0 / -54 / -108
            board.MoveStackToNewPile(0, 1, new Vector2(200f, 50f)); // 拖 1，带上 2
            Assert.AreEqual(2, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 0 }, board.Piles[0].Ids);
            CollectionAssert.AreEqual(new List<int> { 1, 2 }, board.Piles[1].Ids);
            Assert.AreEqual(new Vector2(200f, 50f), board.Piles[1].Cards[0].Position);
            Assert.AreEqual(new Vector2(200f, -4f), board.Piles[1].Cards[1].Position);
        }

        [Test]
        public void MoveStackToNewPileShiftsWholePile()
        {
            var board = new Board();
            board.AddPile(new Pile(new Vector2(10f, 20f), new[] { 0, 1 }));
            board.MoveStackToNewPile(0, 0, new Vector2(50f, 60f));
            Assert.AreEqual(1, board.Piles.Count);
            Assert.AreEqual(new Vector2(50f, 60f), board.Piles[0].Cards[0].Position);
            Assert.AreEqual(new Vector2(50f, 6f), board.Piles[0].Cards[1].Position);
        }

        [Test]
        public void ConsumeRemovesPile()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            board.AddPile(new Pile(Vector2.zero, new[] { 1 }));
            board.ConsumePile(0);
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 1 }, board.Piles[0].Ids);
        }

        [Test]
        public void RemovePileByReference()
        {
            var board = new Board();
            var a = new Pile(Vector2.zero, new[] { 0 });
            var b = new Pile(Vector2.zero, new[] { 1 });
            board.AddPile(a);
            board.AddPile(b);
            Assert.IsTrue(board.RemovePile(a));
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 1 }, board.Piles[0].Ids);
            Assert.IsFalse(board.RemovePile(a));
        }

        [Test]
        public void StackOntoPileTopAnchorsAndReAddsEmptiedPile()
        {
            // 堆在棋盘内：产出插入堆顶，原有卡下移让位
            var board = new Board();
            var pile = new Pile(new Vector2(10f, 20f), new[] { 4 });
            board.AddPile(pile);
            board.StackOntoPileTop(pile, new List<int> { 5, 6 }, new Vector2(10f, 20f));
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 5, 6, 4 }, pile.Ids);
            Assert.AreEqual(new Vector2(10f, 20f), pile.Cards[0].Position);
            Assert.AreEqual(new Vector2(10f, -34f), pile.Cards[1].Position);
            Assert.AreEqual(new Vector2(10f, -88f), pile.Cards[2].Position);

            // 堆被清空移出棋盘后：插入时放回原位，首张产出卡落在 origin
            var lone = new Pile(new Vector2(30f, 40f), new[] { 5 });
            board.AddPile(lone);
            board.RemoveCardFromPile(lone, 5);
            Assert.AreEqual(1, board.Piles.Count); // lone 已移除
            board.StackOntoPileTop(lone, new List<int> { 5, 6 }, new Vector2(30f, 40f));
            Assert.AreEqual(2, board.Piles.Count);
            CollectionAssert.AreEqual(new List<int> { 5, 6 }, lone.Ids);
            Assert.AreEqual(new Vector2(30f, 40f), lone.Cards[0].Position);
            Assert.AreEqual(new Vector2(30f, -14f), lone.Cards[1].Position);
        }

        [Test]
        public void SimultaneousConsumeAndSpawnPreservesPileOrderAndNotifiesOnce()
        {
            var board = new Board();
            var pile = new Pile(Vector2.zero, new[] { 5 });
            board.AddPile(pile);
            board.AddPile(new Pile(Vector2.right, new[] { 27 }));
            int changes = 0;
            board.Changed += () => changes++;

            board.StackOntoPileTop(pile, new[] { 5, 27 }, Vector2.zero, consumeId: 5);

            Assert.AreEqual(1, changes);
            Assert.AreSame(pile, board.Piles[0]);
            CollectionAssert.AreEqual(new[] { 5, 27 }, pile.Ids);
        }

        [Test]
        public void SpawnStackAtFansPositions()
        {
            var board = new Board();
            board.SpawnStackAt(new Vector2(5f, 6f), new[] { 2, 3 });
            Assert.AreEqual(1, board.Piles.Count);
            Assert.AreEqual(new Vector2(5f, 6f), board.Piles[0].Cards[0].Position);
            Assert.AreEqual(new Vector2(5f, -48f), board.Piles[0].Cards[1].Position);
            CollectionAssert.AreEqual(new List<int> { 2, 3 }, board.Piles[0].Ids);
        }
    }
}

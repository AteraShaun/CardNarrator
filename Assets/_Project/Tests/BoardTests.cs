using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class BoardTests
    {
        [Test]
        public void MoveTopCardMergesAndRemovesEmptyPile()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            board.AddPile(new Pile(Vector2.zero, new[] { 1 }));
            Assert.IsTrue(board.MoveTopCard(0, 1));
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new[] { 1, 0 }, board.Piles[0].CardIds);
            Assert.IsFalse(board.MoveTopCard(0, 0));
        }

        [Test]
        public void CardPositionOffsetsDownwardByIndex()
        {
            var pile = new Pile(new Vector2(100f, 200f), new[] { 0, 1, 2 });
            Assert.AreEqual(new Vector2(100f, 200f), PileLayout.GetCardPosition(pile, 0));
            Assert.AreEqual(new Vector2(100f, 146f), PileLayout.GetCardPosition(pile, 1));
            Assert.AreEqual(new Vector2(100f, 92f), PileLayout.GetCardPosition(pile, 2));
        }

        [Test]
        public void ConsumeRemovesPile()
        {
            var board = new Board();
            board.AddPile(new Pile(Vector2.zero, new[] { 0 }));
            board.AddPile(new Pile(Vector2.zero, new[] { 1 }));
            board.ConsumePile(0);
            Assert.AreEqual(1, board.Piles.Count);
            CollectionAssert.AreEqual(new[] { 1 }, board.Piles[0].CardIds);
        }

        [Test]
        public void SpawnStackAtAddsPileAtPosition()
        {
            var board = new Board();
            board.SpawnStackAt(new Vector2(5f, 6f), new[] { 2, 3 });
            Assert.AreEqual(1, board.Piles.Count);
            Assert.AreEqual(new Vector2(5f, 6f), board.Piles[0].Position);
            CollectionAssert.AreEqual(new[] { 2, 3 }, board.Piles[0].CardIds);
        }
    }
}

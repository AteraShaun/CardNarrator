using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class DropResolverTests
    {
        static readonly Vector2 TableHalf = new Vector2(1500f, 1000f);

        [Test]
        public void SnapTargetsTopCardOfLongPile()
        {
            // 长堆：第一张在 (0,0)，堆顶卡在 (0,-216)；落点贴近堆顶而非锚点
            var piles = new List<Pile>
            {
                new Pile(Vector2.zero, new[] { 0, 1, 2, 3, 4 }),
                new Pile(new Vector2(800f, 400f), new[] { 5 })
            };
            var d = DropResolver.Resolve(piles, 1, 0, new Vector2(0f, -226f), TableHalf);
            Assert.AreEqual(DropAction.StackOntoPile, d.Action);
            Assert.AreEqual(0, d.TargetPile);
        }

        [Test]
        public void DroppingBackAtOriginalSpotCancels()
        {
            var piles = new List<Pile> { new Pile(Vector2.zero, new[] { 0, 1, 2 }) };
            // 被拖的卡原位置在 (0,0)，放回其 12 单位内 = 取消还原
            var d = DropResolver.Resolve(piles, 0, 0, new Vector2(0f, 12f), TableHalf);
            Assert.AreEqual(DropAction.Reject, d.Action);
        }

        [Test]
        public void SmallDragAwayFromOriginalSpotCreatesNewPile()
        {
            var piles = new List<Pile> { new Pile(Vector2.zero, new[] { 0, 1, 2 }) };
            // 小幅拖动（60 单位）不再被判为"放回原位"，而是在落点形成新堆
            var d = DropResolver.Resolve(piles, 0, 0, new Vector2(0f, 60f), TableHalf);
            Assert.AreEqual(DropAction.NewPile, d.Action);
            Assert.AreEqual(new Vector2(0f, 60f), d.Anchor);
        }

        [Test]
        public void OtherPileSnapBeatsOwnPileCancel()
        {
            var piles = new List<Pile>
            {
                new Pile(new Vector2(0f, 0f), new[] { 0 }),
                new Pile(new Vector2(10f, 0f), new[] { 1 })
            };
            var d = DropResolver.Resolve(piles, 1, 0, new Vector2(5f, 0f), TableHalf);
            Assert.AreEqual(DropAction.StackOntoPile, d.Action);
            Assert.AreEqual(0, d.TargetPile);
        }

        [Test]
        public void InsideTableCreatesNewPileAtDropPoint()
        {
            var piles = new List<Pile> { new Pile(Vector2.zero, new[] { 0 }) };
            var d = DropResolver.Resolve(piles, 0, 0, new Vector2(700f, 400f), TableHalf);
            Assert.AreEqual(DropAction.NewPile, d.Action);
            Assert.AreEqual(new Vector2(700f, 400f), d.Anchor);
        }

        [Test]
        public void OutsideTableRejects()
        {
            var piles = new List<Pile> { new Pile(Vector2.zero, new[] { 0 }) };
            var d = DropResolver.Resolve(piles, 0, 0, new Vector2(1600f, 0f), TableHalf);
            Assert.AreEqual(DropAction.Reject, d.Action);
        }
    }
}

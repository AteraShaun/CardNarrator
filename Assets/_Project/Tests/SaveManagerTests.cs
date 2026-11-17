using System.IO;
using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class SaveManagerTests
    {
        string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "cn_test_" + System.Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }

        [Test]
        public void SaveLoadRoundTrip()
        {
            var manager = new SaveManager(_path);
            var data = new SaveData { turnNumber = 7 };
            data.piles.Add(new PileState(new Vector2(3.5f, -4.25f), new[] { 0, 1, 2 }));
            manager.Save(data);
            Assert.IsTrue(manager.Exists);
            var loaded = manager.Load();
            Assert.AreEqual(7, loaded.turnNumber);
            Assert.AreEqual(1, loaded.piles.Count);
            Assert.AreEqual(3.5f, loaded.piles[0].x, 0.0001f);
            Assert.AreEqual(-4.25f, loaded.piles[0].y, 0.0001f);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, loaded.piles[0].ids);
            manager.Delete();
            Assert.IsFalse(manager.Exists);
        }
    }
}

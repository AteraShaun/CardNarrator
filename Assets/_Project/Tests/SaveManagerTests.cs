using System.Collections.Generic;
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
            var cards = new List<PileCard>
            {
                new PileCard(0, new Vector2(3.5f, -4.25f)),
                new PileCard(1, new Vector2(3.5f, -58.25f))
            };
            var data = new SaveData { turnNumber = 7 };
            data.piles.Add(new PileState(cards));
            data.firedRecipes.Add("r_02");
            manager.Save(data);
            Assert.IsTrue(manager.IsValid());
            var loaded = manager.Load();
            Assert.AreEqual(7, loaded.turnNumber);
            Assert.AreEqual(1, loaded.piles.Count);
            CollectionAssert.AreEqual(new List<int> { 0, 1 }, loaded.piles[0].ids);
            Assert.AreEqual(new Vector2(3.5f, -4.25f), loaded.piles[0].positions[0]);
            Assert.AreEqual(new Vector2(3.5f, -58.25f), loaded.piles[0].positions[1]);
            CollectionAssert.AreEqual(new List<string> { "r_02" }, loaded.firedRecipes);
            manager.Delete();
            Assert.IsFalse(manager.Exists);
        }

        [Test]
        public void LegacySaveWithoutPositionsIsInvalidated()
        {
            var manager = new SaveManager(_path);
            // 旧格式：只有 ids、没有逐卡位置
            File.WriteAllText(_path, "{\"turnNumber\":2,\"piles\":[{\"ids\":[0,1],\"positions\":[]}]}");
            Assert.IsFalse(manager.IsValid());
            Assert.IsNull(manager.Load());
            Assert.IsFalse(manager.Exists); // Load 顺带删除旧档
        }

        [Test]
        public void CheckingInvalidSaveDoesNotDeleteItUntilLoad()
        {
            var manager = new SaveManager(_path);
            File.WriteAllText(_path, "{");
            Assert.IsFalse(manager.IsValid());
            Assert.IsTrue(manager.Exists);
            Assert.IsNull(manager.Load());
            Assert.IsFalse(manager.Exists);
        }

        [Test]
        public void IsValidFalseWhenNoFile()
        {
            Assert.IsFalse(new SaveManager(_path).IsValid());
        }
    }
}

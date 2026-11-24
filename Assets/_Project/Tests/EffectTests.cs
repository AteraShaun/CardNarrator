using NUnit.Framework;
using UnityEngine;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class EffectTests
    {
        [Test]
        public void SubtitleEffectForwardsTextAndOrigin()
        {
            var context = new EffectContext { EffectOrigin = new Vector2(3f, 4f) };
            string text = null;
            Vector2? origin = null;
            context.SubtitleSink = (t, o) => { text = t; origin = o; };
            new SubtitleEffect().Execute(context, new EffectSpec { Type = "subtitle", Parameter = "你好" });
            Assert.AreEqual("你好", text);
            Assert.AreEqual(new Vector2(3f, 4f), origin);
        }

        [Test]
        public void SubtitleEffectForwardsNullOrigin()
        {
            var context = new EffectContext();
            Vector2? origin = new Vector2(99f, 99f);
            context.SubtitleSink = (t, o) => origin = o;
            new SubtitleEffect().Execute(context, new EffectSpec { Type = "subtitle", Parameter = "x" });
            Assert.IsNull(origin);
        }
    }
}

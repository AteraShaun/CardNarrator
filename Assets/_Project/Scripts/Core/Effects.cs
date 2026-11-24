using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardNarrator.Core
{
    // 效果层采用策略模式：每种效果一个类，EffectRegistry 按类型名查实现。
    // 加新效果 = 新建一个类 + 注册一行，不改任何旧代码（开闭原则）。
    public interface IEffect
    {
        void Execute(EffectContext context, EffectSpec spec);
    }

    public interface IEffectRegistry
    {
        IEffect Resolve(string type);
    }

    public class EffectRegistry : IEffectRegistry
    {
        readonly Dictionary<string, IEffect> _map = new Dictionary<string, IEffect>();

        public void Register(string type, IEffect effect) => _map[type] = effect;

        public IEffect Resolve(string type)
        {
            if (_map.TryGetValue(type, out var effect)) return effect;
            throw new InvalidOperationException($"未注册的效果类型: {type}");
        }
    }

    public class EffectContext
    {
        // 效果的"工具箱"：效果类不自己找单例，只使用注入给它的能力。
        // 未来新效果需要新能力时往这里加字段即可，IEffect 签名不用变。
        public Board Board;
        public int TurnNumber;
        // 触发本次效果的牌堆位置（TurnManager 在执行效果前写入）；null 表示无触发位置
        public Vector2? EffectOrigin;
        // 三个 sink 由 UI 层注入真实实现；测试里可以换成记录器
        public Action<string, Vector2?> SubtitleSink;
        public Action<string> SoundSink;
        public Action<string> EndingSink;
    }

    public class SubtitleEffect : IEffect
    {
        public void Execute(EffectContext context, EffectSpec spec)
            => context.SubtitleSink?.Invoke(spec.Parameter, context.EffectOrigin);
    }

    public class SoundEffect : IEffect
    {
        public void Execute(EffectContext context, EffectSpec spec)
            => context.SoundSink?.Invoke(spec.Parameter);
    }

    public class DeathEffect : IEffect
    {
        public void Execute(EffectContext context, EffectSpec spec)
            => context.EndingSink?.Invoke(spec.Parameter);
    }

    public class VictoryEffect : IEffect
    {
        public void Execute(EffectContext context, EffectSpec spec)
            => context.EndingSink?.Invoke(spec.Parameter);
    }
}

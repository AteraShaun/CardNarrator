using System;
using System.Collections.Generic;

namespace CardNarrator.Core
{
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
        public Board Board;
        public int TurnNumber;
        public Action<string> SubtitleSink;
        public Action<string> SoundSink;
        public Action<string> EndingSink;
    }

    public class SubtitleEffect : IEffect
    {
        public void Execute(EffectContext context, EffectSpec spec)
            => context.SubtitleSink?.Invoke(spec.Parameter);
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

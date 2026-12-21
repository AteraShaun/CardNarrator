using System.Collections.Generic;

namespace CardNarrator.Core
{
    public struct CardData
    {
        public int Id;
        public string Name;
        public string Image;
        public string Description;
    }

    public class EffectSpec
    {
        public string Type;
        public string Parameter;
        public override string ToString() => $"{Type} {Parameter}";
    }

    public class RecipeData
    {
        public string Id;
        public List<int> Inputs = new List<int>();
        public List<int> Outputs = new List<int>();
        public int Probability;
        public bool Once;
        public List<EffectSpec> Effects = new List<EffectSpec>();
        public int SourceLine;
        public override string ToString() => $"[{string.Join(" ", Inputs)}] -> [{string.Join(" ", Outputs)}] {Probability}%";
    }

    public class EndingData
    {
        public string Id;
        public string Text;
        public string BackgroundKey;
    }

    public enum HazardScope
    {
        Pile,   // 逐堆判定：每个含触发卡的牌堆独立掷骰
        Global  // 全场判定：所有牌堆合计计数，只掷一次
    }

    public enum HazardAction
    {
        Trigger,     // 常规触发：掷骰、移除触发卡、产出、效果
        RemoveExtra  // 全场唯一：总数达到阈值时保留最早一张、移除其余
    }

    public class HazardData
    {
        public int CardId;
        public HazardScope Scope;
        public HazardAction Action = HazardAction.Trigger;
        public int Threshold;
        public int Probability;
        public bool ConsumeOne;
        public List<int> Outputs = new List<int>();
        public List<EffectSpec> Effects = new List<EffectSpec>();
        public int SourceLine;
        public override string ToString()
            => $"[{CardId}] scope={Scope} threshold={Threshold} {Probability}%";
    }
}

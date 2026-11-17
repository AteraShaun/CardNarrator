using System.Collections.Generic;

namespace CardNarrator.Core
{
    public struct CardData
    {
        public int Id;
        public string Name;
        public string Image;
        public string Description;
        public int SourceLine;
    }

    public class EffectSpec
    {
        public string Type;
        public string Parameter;
        public override string ToString() => $"{Type} {Parameter}";
    }

    public class RecipeData
    {
        public List<int> Inputs = new List<int>();
        public List<int> Outputs = new List<int>();
        public int Probability;
        public List<EffectSpec> Effects = new List<EffectSpec>();
        public int SourceLine;
        public override string ToString() => $"[{string.Join(" ", Inputs)}] -> [{string.Join(" ", Outputs)}] {Probability}%";
    }

    public class EndingData
    {
        public string Id;
        public string Text;
        public string BackgroundKey;
        public int SourceLine;
    }
}

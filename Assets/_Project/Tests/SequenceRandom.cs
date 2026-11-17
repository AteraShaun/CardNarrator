using System.Collections.Generic;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class SequenceRandom : IRandom
    {
        readonly Queue<int> _values;

        public SequenceRandom(params int[] values)
        {
            _values = new Queue<int>(values);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            int v = _values.Count > 0 ? _values.Dequeue() : 0;
            int span = maxExclusive - minInclusive;
            return minInclusive + ((v % span) + span) % span;
        }
    }
}

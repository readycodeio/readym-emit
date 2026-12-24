using System.Collections.Generic;

namespace ReadyM.Emit
{
    internal class LabelComparer : IEqualityComparer<LabelHandle>
    {
        public bool Equals(LabelHandle x, LabelHandle y)
            => x.labelIndex == y.labelIndex;

        public int GetHashCode(LabelHandle obj)
            => obj.GetHashCode();
    }
}

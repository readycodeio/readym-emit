using System.Collections.Generic;

namespace ReadyM.Emit
{
    internal class DebugInfoComparer : IEqualityComparer<DebugInfoHandle>
    {
        public bool Equals(DebugInfoHandle x, DebugInfoHandle y)
            => x.debugIndex == y.debugIndex;

        public int GetHashCode(DebugInfoHandle obj)
            => obj.debugIndex;
    }
}

using System.Collections.Generic;

namespace ReadyM.Emit
{
    internal class LocalVarComparer : IEqualityComparer<LocalVarHandle>
    {
        public bool Equals(LocalVarHandle x, LocalVarHandle y)
            => x.localVarIndex == y.localVarIndex;

        public int GetHashCode(LocalVarHandle obj)
            => obj.localVarIndex;
    }
}

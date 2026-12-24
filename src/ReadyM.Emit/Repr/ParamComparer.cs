using System.Collections.Generic;

namespace ReadyM.Emit
{
    internal class ParamComparer : IEqualityComparer<ParamHandle>
    {
        public bool Equals(ParamHandle x, ParamHandle y)
            => x.paramIndex == y.paramIndex;

        public int GetHashCode(ParamHandle obj)
            => obj.paramIndex;
    }
}

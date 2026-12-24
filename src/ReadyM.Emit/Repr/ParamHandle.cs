using System;

namespace ReadyM.Emit
{
    public struct ParamHandle : IEquatable<ParamHandle>
    {
        public readonly int paramIndex;

        public ParamHandle(int paramIndex)
        {
            this.paramIndex = paramIndex;
        }

        public bool Equals(ParamHandle other)
            => paramIndex == other.paramIndex;

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            return obj is ParamHandle other && Equals(other);
        }

        public override int GetHashCode()
            => paramIndex;
    }
}

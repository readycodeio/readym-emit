using System;

namespace ReadyM.Emit
{
    public struct DebugInfoHandle : IEquatable<DebugInfoHandle>
    {
        public readonly int debugIndex;

        public DebugInfoHandle(int debugIndex)
        {
            this.debugIndex = debugIndex;
        }

        public bool Equals(DebugInfoHandle other)
            => debugIndex == other.debugIndex;

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            return obj is DebugInfoHandle other && Equals(other);
        }

        public override int GetHashCode()
            => debugIndex;
    }
}

using System;

namespace ReadyM.Emit
{
    public struct DocHandle : IEquatable<DocHandle>
    {
        public readonly int docIndex;

        public DocHandle(int docIndex)
        {
            this.docIndex = docIndex;
        }

        public bool Equals(DocHandle other)
            => docIndex == other.docIndex;

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            return obj is DocHandle other && Equals(other);
        }

        public override int GetHashCode()
            => docIndex;

        public static bool operator ==(DocHandle x, DocHandle y)
            => x.docIndex == y.docIndex;

        public static bool operator !=(DocHandle x, DocHandle y)
            => x.docIndex != y.docIndex;

        public static DocHandle Invalid => new DocHandle(-1);
    }
}

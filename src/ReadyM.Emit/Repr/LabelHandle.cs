namespace ReadyM.Emit
{
    public struct LabelHandle
    {
        public readonly int labelIndex;

        public LabelHandle(int labelIndex)
        {
            this.labelIndex = labelIndex;
        }

        public bool Equals(LabelHandle other)
            => labelIndex == other.labelIndex;

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            return obj is LabelHandle other && Equals(other);
        }

        public override int GetHashCode()
            => labelIndex;
    }
}

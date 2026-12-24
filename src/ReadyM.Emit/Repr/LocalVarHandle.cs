namespace ReadyM.Emit
{
    public readonly struct LocalVarHandle
    {
        public readonly int localVarIndex;

        public LocalVarHandle(int localVarIndex)
        {
            this.localVarIndex = localVarIndex;
        }

        public static LocalVarHandle Null
            => new LocalVarHandle(-1);
    }
}

namespace ReadyM.Emit
{
    public readonly struct DebugHandle
    {
        private readonly int _debugIndex;

        public int debugIndex
            => _debugIndex - 1;

        public DebugHandle(int debugIndex)
        {
            _debugIndex = debugIndex + 1;
        }
    }
}

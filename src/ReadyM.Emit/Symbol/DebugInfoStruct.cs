namespace ReadyM.Emit
{
    public struct DebugInfoStruct
    {
        public readonly DocHandle docHandle;
        public readonly int startLine;
        public readonly int startColumn;
        public readonly int endLine;
        public readonly int endColumn;

        public DebugInfoStruct(
            DocHandle docHandle,
            int startLine,
            int startColumn,
            int endLine,
            int endColumn
        )
        {
            this.docHandle = docHandle;
            this.startLine = startLine;
            this.startColumn = startColumn;
            this.endLine = endLine;
            this.endColumn = endColumn;
        }
    }
}

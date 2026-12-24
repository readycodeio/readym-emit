using System.Reflection;

namespace ReadyM.Emit.Decompile
{
    public struct ExcClauseStruct
    {
        public ExceptionHandlingClauseOptions flags;
        public TypeStruct catchType;
        public LabelHandle tryLabel;
        public LabelHandle tryEndLabel;
        public LabelHandle filterLabel;
        public LabelHandle handlerLabel;
        public LabelHandle handlerEndLabel;
    }
}

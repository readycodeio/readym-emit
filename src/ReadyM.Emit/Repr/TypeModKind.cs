namespace ReadyM.Emit
{
    public enum TypeModKind
    {
        None = 0,
        Ptr = 1,
        ByRef = 2,
        Array = 3,
        RankedArray = 4,
        FuncPtr = 5,
        ReqMod = 6,
        OptMod = 7,
    }
}

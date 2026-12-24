using System;
using System.Reflection;

namespace ReadyM.Emit
{
    public interface IMetadataResolver
    {
        MemberInfo ResolveMember(int token);
        Type ResolveType(int token);
        MethodBase ResolveMethod(int token);
        FieldInfo ResolveField(int token);
    }
}

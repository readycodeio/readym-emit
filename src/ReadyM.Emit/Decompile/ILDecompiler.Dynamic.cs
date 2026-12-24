using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace ReadyM.Emit.Decompile
{
    internal static partial class ILDecompiler
    {
        internal static int GetCodeSize(DynamicMethod method)
        {
            var resolver = typeof(DynamicMethod).GetField("_resolver", InstanceFields)?.GetValue(method);
            var code = resolver?.GetType().GetField("m_code", InstanceFields)?.GetValue(resolver);
            return code is byte[] bytes ? bytes.Length : -1;
        }

        // All private CoreCLR layout dependencies are confined to this file.
        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static T Field<T>(object source, string name, bool optional = false)
        {
            var field = source.GetType().GetField(name, InstanceFields);
            if (field != null)
            {
                var value = field.GetValue(source);
                if (value is T result)
                    return result;
                if (optional && value == null)
                    return default;
            }
            throw new PlatformNotSupportedException($"Unsupported CoreCLR field {source.GetType().Name}.{name}.");
        }

        private static void ReadDynamicMethod(ILMethod result, DynamicMethod method)
        {
            if (Environment.Version.Major != 10)
                throw new PlatformNotSupportedException("Reading dynamic methods requires the .NET 10 CoreCLR layout.");

            var resolver = Field<object>(method, "_resolver", optional: true)
                ?? throw new InvalidOperationException("Finalize the dynamic method with CreateDelegate before reading it.");
            if (Field<object>(method, "_dynamicILInfo", optional: true) != null)
                throw new NotSupportedException("Raw DynamicILInfo bodies are unsupported. Use ILGenerator.");

            var generator = Field<ILGenerator>(method, "_ilGenerator");
            var scope = Field<object>(resolver, "m_scope");
            if (generator.GetType().FullName != "System.Reflection.Emit.DynamicILGenerator" ||
                resolver.GetType().FullName != "System.Reflection.Emit.DynamicResolver" ||
                !ReferenceEquals(Field<DynamicMethod>(resolver, "m_method"), method) ||
                !ReferenceEquals(Field<object>(generator, "m_scope"), scope))
                throw new PlatformNotSupportedException("Expected a CoreCLR ILGenerator and its finalized resolver.");

            var localSignature = Field<byte[]>(resolver, "m_localSignature");
            var tokens = new DynamicTokens(Field<List<object>>(scope, "m_tokens"), localSignature);
            ReadParameters(result.body, method);
            result.body.InitLocals = method.InitLocals;
            var reader = new ByteReader(localSignature);
            var locals = SignatureUtils.ReadLocalSignature(ref reader, tokens);
            for (int i = 0; i < locals.locals.Length; i++)
                result.body.AddLocalVar(locals.locals[i], locals.pinned[i]);

            var context = ReadCode(result, Field<byte[]>(resolver, "m_code"), tokens);
            if (Field<Array>(resolver, "m_exceptions", optional: true) is { } regions)
            {
                foreach (var region in regions)
                    ReadRegion(context, region);
            }
            GC.KeepAlive(method);
        }

        private static void ReadRegion(Context context, object region)
        {
            var start = Field<int>(region, "m_startAddr");
            var end = Field<int>(region, "m_endAddr");
            var handlers = Field<int[]>(region, "m_catchAddr");
            var ends = Field<int[]>(region, "m_catchEndAddr");
            var filters = Field<int[]>(region, "m_filterAddr");
            var caught = Field<Type[]>(region, "m_catchClass");
            var kinds = Field<int[]>(region, "m_type");
            var count = Field<int>(region, "m_currentCatch");
            for (int i = 0; i < count; i++)
            {
                var flags = (ExceptionHandlingClauseOptions)kinds[i];
                // A combined catch/finally protects the catch handlers with the outer finally.
                var tryEnd = flags == ExceptionHandlingClauseOptions.Finally
                    ? Field<int>(region, "m_endFinally")
                    : end;
                context.AddRegion(flags, start, tryEnd, handlers[i], ends[i], caught[i], filters[i]);
            }
        }

        private sealed class DynamicTokens(List<object> tokens, byte[] localSignature)
            : ICodeResolver, IRuntimeSignatureResolver
        {
            private object Token(int token)
            {
                int index = token & 0x00ffffff;
                if (index == 0 || index >= tokens.Count || tokens[index] == null)
                    throw new BadImageFormatException($"Unknown dynamic token 0x{token:x8}.");
                return tokens[index];
            }

            public Type ResolveInternalType(ref ByteReader reader)
            {
                // ELEMENT_TYPE_INTERNAL contains a live runtime handle. Only ILGenerator's own
                // finalized local signature is trusted, never a module blob or a raw call-site.
                if (!ReferenceEquals(reader.bytes, localSignature))
                    throw new NotSupportedException("Embedded runtime handles outside the local signature are unsupported.");
                nint value = IntPtr.Size == 8 ? (nint)reader.ReadInt64() : reader.ReadInt32();
                return Type.GetTypeFromHandle(RuntimeTypeHandle.FromIntPtr(value));
            }

            public MemberInfo ResolveMember(int token)
            {
                var value = Token(token);
                return value switch
                {
                    RuntimeTypeHandle type => Type.GetTypeFromHandle(type),
                    RuntimeMethodHandle method => MethodBase.GetMethodFromHandle(method),
                    RuntimeFieldHandle field => FieldInfo.GetFieldFromHandle(field),
                    DynamicMethod dynamicMethod => dynamicMethod,
                    _ when value.GetType().FullName == "System.Reflection.Emit.GenericMethodInfo" =>
                        MethodBase.GetMethodFromHandle(Field<RuntimeMethodHandle>(value, "m_methodHandle"),
                            Field<RuntimeTypeHandle>(value, "m_context")),
                    _ when value.GetType().FullName == "System.Reflection.Emit.GenericFieldInfo" =>
                        FieldInfo.GetFieldFromHandle(Field<RuntimeFieldHandle>(value, "m_fieldHandle"),
                            Field<RuntimeTypeHandle>(value, "m_context")),
                    _ => throw new NotSupportedException($"Unsupported dynamic token kind {value.GetType()}.")
                };
            }

            public Type ResolveType(int token) => (Type)ResolveMember(token);
            public MethodBase ResolveMethod(int token) => (MethodBase)ResolveMember(token);
            public FieldInfo ResolveField(int token) => (FieldInfo)ResolveMember(token);
            public string ResolveString(int token) => (string)Token(token);
            public byte[] ResolveSignature(int token) => (byte[])Token(token);
        }
    }
}

using System;
using System.Reflection;
using System.Reflection.Emit;
using ReadyM.Emit.Compile;
using ReadyM.Emit.Decompile;

namespace ReadyM.Emit
{
    public class ILMethod
    {
        private readonly Type[] _genericTypeArgs;
        private readonly Type[] _genericMethodArgs;
        private readonly ILBody _body;

        public ILBody body => _body;

        public ILMethod(Type[] genericTypeArgs, Type[] genericMethodArgs)
        {
            _genericTypeArgs = genericTypeArgs;
            _genericMethodArgs = genericMethodArgs;
            _body = new ILBody();
        }

        /// <summary>The return type for a method read from the runtime.</summary>
        public Type ReturnType { get; private set; }

        /// <summary>Reads a closed method or a finalized CoreCLR dynamic method.
        /// Instance methods have an explicit receiver at argument zero.
        /// Only use with trusted, runtime-generated methods.</summary>
        public static ILMethod Read(MethodInfo method)
        {
            ArgumentNullException.ThrowIfNull(method);
            if (method.ContainsGenericParameters || (method.CallingConvention & CallingConventions.VarArgs) != 0)
                throw new NotSupportedException("A closed, fixed-arity method is required.");

            var result = new ILMethod(
                method.DeclaringType?.GetGenericArguments(),
                method.IsGenericMethod ? method.GetGenericArguments() : null)
            {
                ReturnType = method.ReturnType
            };
            ILDecompiler.ReadMethod(result, method);
            return result;
        }

        /// <summary>Returns the IL byte count without decoding instructions, or -1 if unavailable.</summary>
        public static int GetCodeSize(MethodInfo method)
        {
            ArgumentNullException.ThrowIfNull(method);
            if (method is DynamicMethod dynamicMethod)
                return ILDecompiler.GetCodeSize(dynamicMethod);
            return method.GetMethodBody()?.GetILAsByteArray()?.Length ?? -1;
        }

        /// <summary>Emits the current body with its original return type and explicit parameters.
        /// The caller supplies the module for visibility and binds any closure separately.</summary>
        public DynamicMethod Emit(string name, Module module)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(module);
            if (ReturnType == null)
                throw new InvalidOperationException("For a hand-built body, specify a return type with ReflectionWriter.WriteDynamicMethod.");
            var types = new Type[body.GetParamCount()];
            for (var i = 0; i < types.Length; i++)
                types[i] = body.GetParamType(body.GetParam(i)).ToType(out _);
            return ReflectionWriter.WriteDynamicMethod(name, ReturnType, types, this, module);
        }

        public string ResolveString(int token, Module module)
            => module.ResolveString(token);

        public MemberInfo ResolveMember(int token, Module module)
            => module.ResolveMember(token, _genericTypeArgs, _genericMethodArgs);

        public Type ResolveType(int token, Module module)
            => module.ResolveType(token, _genericTypeArgs, _genericMethodArgs);

        public MethodBase ResolveMethod(int token, Module module)
            => module.ResolveMethod(token, _genericTypeArgs, _genericMethodArgs);

        public FieldInfo ResolveField(int token, Module module)
            => module.ResolveField(token, _genericTypeArgs, _genericMethodArgs);
    }
}

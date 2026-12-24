using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using ReadyM.Emit.Compile;
using ReadyM.Emit.Decompile;
using Xunit;

namespace ReadyM.Emit.Tests
{
    public class WriterTests
    {
        private static T Write<T>(ILMethod method) where T : Delegate
            => ReflectionWriter.WriteMethod<T>("Copy", method, typeof(WriterTests).Module);

        private static MethodInfo WriteToType(ILMethod method, Type returnType, params Type[] parameters)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Copy"), AssemblyBuilderAccess.RunAndCollect);
            var type = assembly.DefineDynamicModule("Copy").DefineType("Example", TypeAttributes.Public);
            var copy = type.DefineMethod("Copy", MethodAttributes.Public | MethodAttributes.Static, returnType, parameters);
            ReflectionWriter.WriteMethod(copy, method);
            return type.CreateType().GetMethod("Copy");
        }

        [Fact]
        public void ParallelWritersUseIndependentLabelsAndLocalSlots()
        {
            var method = new ILMethod(null, null);
            var body = method.body;
            body.AddParam(new TypeStruct(typeof(int)));
            var first = body.AddLabel();
            var second = body.AddLabel();
            var local = body.AddLocalVar(new TypeStruct(typeof(int)));
            body.AddInstr(InstructionStruct.Ldarg_S(0));
            body.AddInstr(InstructionStruct.Stloc_S(local));
            body.AddInstr(InstructionStruct.Ldloc_S(local));
            body.AddInstr(InstructionStruct.Switch([first, second, first]));
            body.AddInstr(InstructionStruct.Ldc_I4(-1));
            body.AddInstr(InstructionStruct.Ret());
            body.SetOffset(first, body.AddInstr(InstructionStruct.Ldc_I4(10)));
            body.AddInstr(InstructionStruct.Ret());
            body.SetOffset(second, body.AddInstr(InstructionStruct.Ldc_I4(20)));
            body.AddInstr(InstructionStruct.Ret());

            Parallel.For(0, 64, _ =>
            {
                var copy = Write<Func<int, int>>(method);
                Assert.Equal(10, copy(0));
                Assert.Equal(20, copy(1));
                Assert.Equal(10, copy(2));
                Assert.Equal(-1, copy(3));
            });
        }

        [Fact]
        public void InsertionsCanWidenShortBranches()
        {
            var method = new ILMethod(null, null);
            var body = method.body;
            var target = body.AddLabel();
            body.AddInstr(InstructionStruct.Br_S(target));
            var value = body.AddInstr(InstructionStruct.Ldc_I4(47));
            body.SetOffset(target, value);
            body.AddInstr(InstructionStruct.Ret());
            for (int i = 0; i < 140; i++)
                body.AddBefore(value, InstructionStruct.Nop());
            Assert.Equal(47, Write<Func<int>>(method)());
            Assert.Throws<InvalidOperationException>(() => body.SetOffset(target, body.NextInstrHandle()));
        }

        [Fact]
        public void TokensKeepTheirMemberAndRuntimeHandle()
        {
            static T RoundTrip<T>(InstructionStruct instruction)
            {
                var method = new ILMethod(null, null);
                method.body.AddInstr(instruction);
                method.body.AddInstr(InstructionStruct.Ret());
                Assert.Contains("ldtoken", instruction.ToString());
                return Write<Func<T>>(method)();
            }

            var type = typeof(string);
            var field = type.GetField(nameof(string.Empty));
            var method = type.GetMethod(nameof(string.IsNullOrEmpty));
            var ctor = type.GetConstructor([typeof(char), typeof(int)]);
            Assert.Equal(type.TypeHandle, RoundTrip<RuntimeTypeHandle>(InstructionStruct.Ldtoken(type)));
            Assert.Equal(field.FieldHandle, RoundTrip<RuntimeFieldHandle>(InstructionStruct.Ldtoken(field)));
            Assert.Equal(method.MethodHandle, RoundTrip<RuntimeMethodHandle>(InstructionStruct.Ldtoken(method)));
            Assert.Equal(ctor.MethodHandle, RoundTrip<RuntimeMethodHandle>(InstructionStruct.Ldtoken(ctor)));
        }

        [Fact]
        public void ModifiersDoNotDuplicateByRefOrTurnValueParametersIntoReferences()
        {
            var type = new TypeStruct(typeof(int).MakeByRefType());
            Assert.False(type.HasMods());
            type.AddMod(TypeModStruct.OutParam());
            Assert.True(type.HasMods());
            Assert.Equal(typeof(int).MakeByRefType(), type.ToType(out var attrs));
            Assert.Equal(ParameterAttributes.Out, attrs);
            var input = new TypeStruct(typeof(int));
            input.AddMod(TypeModStruct.InParam());
            Assert.Equal(typeof(int), input.ToType(out attrs));
            Assert.Equal(ParameterAttributes.In, attrs);
        }

        [Fact]
        public void RuntimeTypePreservesPinnedLocalsAndInitializationFlag()
        {
            var method = new ILMethod(null, null);
            method.body.InitLocals = false;
            method.body.AddLocalVar(new TypeStruct(typeof(byte[])), pinned: true);
            method.body.AddSequencePoint(0, "source.cs", 1, 1, 1, 10);
            method.body.AddInstr(InstructionStruct.Ret());
            var copy = WriteToType(method, typeof(void)).GetMethodBody();
            Assert.False(copy.InitLocals);
            Assert.True(Assert.Single(copy.LocalVariables).IsPinned);
        }

        [Fact]
        public void PersistedAssemblyCanRecordSequencePoints()
        {
            var assembly = new PersistedAssemblyBuilder(new AssemblyName("Copy"), typeof(object).Assembly);
            var type = assembly.DefineDynamicModule("Copy").DefineType("Example", TypeAttributes.Public);
            var copy = type.DefineMethod("Copy", MethodAttributes.Public | MethodAttributes.Static, typeof(void), Type.EmptyTypes);
            var method = new ILMethod(null, null);
            method.body.AddSequencePoint(0, "source.cs", 1, 1, 1, 10);
            method.body.AddInstr(InstructionStruct.Ret());
            ReflectionWriter.WriteMethod(copy, method);
            type.CreateType();
            assembly.GenerateMetadata(out _, out _, out var debug);
            Assert.Equal(1, debug.GetRowCount(System.Reflection.Metadata.Ecma335.TableIndex.Document));
        }

        [Fact]
        public void ManagedCallSiteRetainsSignature()
        {
            var method = new ILMethod(null, null);
            var integer = new TypeStruct(typeof(int));
            method.body.AddParam(integer);
            method.body.AddInstr(InstructionStruct.Ldarg(0));
            method.body.AddInstr(InstructionStruct.Ldftn(typeof(Math).GetMethod(nameof(Math.Abs), [typeof(int)])));
            method.body.AddInstr(InstructionStruct.Calli(new CallSiteStruct(
                parameters: [integer], returnType: integer, managed: true)));
            method.body.AddInstr(InstructionStruct.Ret());
            Assert.Equal(17, Write<Func<int, int>>(method)(-17));
        }

        [Fact]
        public void DynamicCatchAndFinallyPreserveCleanup()
        {
            int calls = 0;
            Action cleanup = () => calls++;
            var input = Expression.Parameter(typeof(int));
            var guarded = Expression.TryCatchFinally(
                Expression.Divide(Expression.Constant(24), input),
                Expression.Invoke(Expression.Constant(cleanup)),
                Expression.Catch(typeof(DivideByZeroException), Expression.Constant(-1)));
            var original = Expression.Lambda<Func<int, int>>(guarded, input).Compile();
            var copy = ILMethod.Read(original.Method).Emit("Copy", original.Method.Module)
                .CreateDelegate<Func<int, int>>(original.Target);
            Assert.Equal(6, copy(4));
            Assert.Equal(1, calls);
            Assert.Equal(-1, copy(0));
            Assert.Equal(2, calls);
        }

        [Fact]
        public void DynamicFaultOnlyRunsWhenAnExceptionEscapes()
        {
            int calls = 0;
            Action cleanup = () => calls++;
            var input = Expression.Parameter(typeof(int));
            var guarded = Expression.TryFault(
                Expression.Divide(Expression.Constant(24), input),
                Expression.Invoke(Expression.Constant(cleanup)));
            var original = Expression.Lambda<Func<int, int>>(guarded, input).Compile();
            var copy = ILMethod.Read(original.Method).Emit("Copy", original.Method.Module)
                .CreateDelegate<Func<int, int>>(original.Target);
            Assert.Equal(6, copy(4));
            Assert.Equal(0, calls);
            Assert.Throws<DivideByZeroException>(() => copy(0));
            Assert.Equal(1, calls);
        }

        private static int Filtered(bool match)
        {
            try { throw new ArgumentException(); }
            catch (Exception) when (match) { return 1; }
            catch (ArgumentException) { return 2; }
        }

        [Fact]
        public void FilterAndFallbackCatchRetainDispatchOrder()
        {
            var copy = Write<Func<bool, int>>(ILMethod.Read(((Func<bool, int>)Filtered).Method));
            Assert.Equal(1, copy(true));
            Assert.Equal(2, copy(false));
        }

        [Fact]
        public void NoncontiguousHandlersAreRejectedBeforeExecution()
        {
            var method = new ILMethod(null, null);
            var start = method.body.AddInstr(InstructionStruct.Nop());
            var end = method.body.AddInstr(InstructionStruct.Nop());
            var handler = method.body.AddInstr(InstructionStruct.Endfinally());
            var ret = method.body.AddInstr(InstructionStruct.Ret());
            method.body.AddExcClause(new ExcClauseStruct
            {
                flags = ExceptionHandlingClauseOptions.Finally,
                tryLabel = start,
                tryEndLabel = end,
                handlerLabel = handler,
                handlerEndLabel = ret
            });
            Assert.Throws<NotSupportedException>(() => Write<Action>(method));
        }

        public static int Guarded(int divisor)
        {
            int value;
            try
            {
                value = 24 / divisor;
            }
            catch (DivideByZeroException)
            {
                value = 100;
            }
            finally
            {
                divisor++;
            }
            return value + divisor;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void NestedCatchAndFinallyRunOnDynamicAndRuntimeMethods(int divisor)
        {
            var method = ILMethod.Read(((Func<int, int>)Guarded).Method);
            var expected = Guarded(divisor);
            Assert.Equal(expected, Write<Func<int, int>>(method)(divisor));
            var copy = WriteToType(method, typeof(int), typeof(int));
            Assert.Equal(expected, copy.CreateDelegate<Func<int, int>>()(divisor));
        }
    }
}

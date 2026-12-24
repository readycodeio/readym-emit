using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Xunit;

namespace ReadyM.Emit.Tests
{
    public class ReaderTests
    {
        private static int Guarded(int value)
        {
            try { return 10000 / value; }
            catch (DivideByZeroException) { return -1; }
            finally { GC.KeepAlive(value); }
        }

        [Fact]
        public void OrdinaryMethodUsesInstructionIndexesForRegionsAndSequencePoints()
        {
            var body = ILMethod.Read(((Func<int, int>)Guarded).Method).body;
            AssertRegions(body);
            Assert.True(body.GetSequencePointCount() > 0);
            for (int i = 0; i < body.GetSequencePointCount(); i++)
                Assert.InRange(body.GetSequencePoint(i).offset, 0, body.GetInstrCount() - 1);
        }

        private static void AssertRegions(ILBody body)
        {
            Assert.Equal(2, body.GetExcClauseCount());
            var clauses = Enumerable.Range(0, 2).Select(body.GetExcClause).ToArray();
            var handler = clauses.Single(c => c.flags == ExceptionHandlingClauseOptions.Clause);
            var cleanup = clauses.Single(c => c.flags == ExceptionHandlingClauseOptions.Finally);
            Assert.Equal(typeof(DivideByZeroException), handler.catchType.type);
            Assert.Equal(body.GetLabelOffset(handler.handlerLabel), body.GetLabelOffset(handler.tryEndLabel));
            Assert.Equal(body.GetLabelOffset(cleanup.handlerLabel), body.GetLabelOffset(cleanup.tryEndLabel));
            Assert.True(body.GetLabelOffset(handler.handlerEndLabel) <= body.GetLabelOffset(cleanup.handlerLabel));
            Assert.Equal(OpCodes.Endfinally, body.GetInstr(body.GetLabelOffset(cleanup.handlerEndLabel) - 1).opcode);
        }

        [Fact]
        public void ExpressionRetainsClosureAndNestedExceptionRegions()
        {
            var value = Expression.Parameter(typeof(int));
            var guarded = Expression.TryCatchFinally(
                Expression.Divide(Expression.Constant(10000), value),
                Expression.Call(typeof(GC), nameof(GC.KeepAlive), null, Expression.Convert(value, typeof(object))),
                Expression.Catch(typeof(DivideByZeroException), Expression.Constant(-1)));
            var fn = Expression.Lambda<Func<int, int>>(guarded, value).Compile();
            var body = ILMethod.Read(Assert.IsType<DynamicMethod>(fn.Method)).body;
            AssertRegions(body);
            Assert.Equal(2, body.GetParamCount());
            Assert.Equal(fn.Target.GetType(), body.GetParamType(body.GetParam(0)).type);
        }

        [Fact]
        public void ExpressionResolvesGenericFieldMethodAndStringTokens()
        {
            Expression<Func<StrongBox<List<string>>, bool>> expr = box => box.Value.Contains("item");
            var fn = expr.Compile();
            var body = ILMethod.Read(Assert.IsType<DynamicMethod>(fn.Method)).body;
            var instructions = Enumerable.Range(0, body.GetInstrCount()).Select(body.GetInstr).ToArray();
            Assert.Contains(instructions, i => i.hasFieldValue && i.fieldValue.DeclaringType == typeof(StrongBox<List<string>>));
            Assert.Contains(instructions, i => i.hasMethodValue && i.methodValue.DeclaringType == typeof(List<string>));
            Assert.Contains(instructions, i => i.hasStrValue && i.strValue == "item");
        }

        [Fact]
        public void LocalSignaturesRetainConstructedTypesPinningAndCompressedCounts()
        {
            var method = new DynamicMethod("locals", typeof(void), Type.EmptyTypes) { InitLocals = false };
            var il = method.GetILGenerator();
            il.DeclareLocal(typeof(Dictionary<string, List<DateTime[,]>>[]));
            il.DeclareLocal(typeof(byte[]), pinned: true);
            for (int index = 2; index < 130; ++index)
                il.DeclareLocal(typeof(int));
            il.Emit(OpCodes.Ldloc_S, (byte)129);
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ret);
            method.CreateDelegate<Action>();
            var body = ILMethod.Read(method).body;
            Assert.Equal(130, body.GetLocalVarCount());
            Assert.Equal(typeof(Dictionary<string, List<DateTime[,]>>[]), body.GetLocalVarType(body.GetLocalVar(0)).ToType(out _));
            Assert.True(body.IsPinned(body.GetLocalVar(1)));
            Assert.False(body.InitLocals);
            Assert.Equal(body.GetLocalVar(129), body.GetInstr(0).localVarValue);
        }

        [Fact]
        public void InMemoryAssemblyDoesNotRequireSymbols()
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ReaderFixture"), AssemblyBuilderAccess.RunAndCollect);
            var fixture = assembly.DefineDynamicModule("Fixture").DefineType("Fixture");
            var fn = fixture.DefineMethod("Get", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes);
            var il = fn.GetILGenerator();
            il.Emit(OpCodes.Ldc_I4, 4200);
            il.Emit(OpCodes.Ret);
            var body = ILMethod.Read(fixture.CreateType().GetMethod("Get")).body;
            Assert.Equal(4200, body.GetInstr(0).intValue);
            Assert.Equal(0, body.GetSequencePointCount());
        }

        [Fact]
        public void FiltersAreDistinctFromTypedCatchHandlers()
        {
            static int Filtered(int x)
            {
                try { return 10000 / x; }
                catch (Exception ex) when (ex is DivideByZeroException && x == 0) { return -1; }
            }

            var body = ILMethod.Read(((Func<int, int>)Filtered).Method).body;
            var clause = body.GetExcClause(0);
            Assert.Equal(ExceptionHandlingClauseOptions.Filter, clause.flags);
            Assert.Null(clause.catchType.type);
            Assert.Equal(body.GetLabelOffset(clause.tryEndLabel), body.GetLabelOffset(clause.filterLabel));
            Assert.Equal(OpCodes.Endfilter, body.GetInstr(body.GetLabelOffset(clause.handlerLabel) - 1).opcode);
        }

        [Fact]
        public void DynamicTokensResolveTypeHandlesAndOtherDynamicMethods()
        {
            var other = new DynamicMethod("other", typeof(void), Type.EmptyTypes);
            other.GetILGenerator().Emit(OpCodes.Ret);
            var method = new DynamicMethod("caller", typeof(RuntimeTypeHandle), Type.EmptyTypes);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Call, other);
            il.Emit(OpCodes.Ldtoken, typeof(List<string>));
            il.Emit(OpCodes.Ret);
            method.CreateDelegate<Func<RuntimeTypeHandle>>();
            var body = ILMethod.Read(method).body;
            Assert.Same(other, body.GetInstr(0).methodValue);
            Assert.Equal(typeof(List<string>), body.GetInstr(1).memberValue);
        }

        [Fact]
        public void ManagedIndirectCallIncludesParametersAndReturnType()
        {
            var method = new DynamicMethod("indirect", typeof(int), new[] { typeof(int) });
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldftn, typeof(Math).GetMethod(nameof(Math.Abs), new[] { typeof(int) }));
            il.EmitCalli(OpCodes.Calli, CallingConventions.Standard, typeof(int), new[] { typeof(int) }, null);
            il.Emit(OpCodes.Ret);
            method.CreateDelegate<Func<int, int>>();
            var site = ILMethod.Read(method).body.GetInstr(2).callSiteValue;
            Assert.True(site.managed);
            Assert.Equal(typeof(int), site.returnType.type);
            Assert.Equal(typeof(int), Assert.Single(site.parameters).type);
        }

        [Fact]
        public void RejectsUnfinishedMethodsAndRawDynamicILInfo()
        {
            var method = new DynamicMethod("unfinished", typeof(void), Type.EmptyTypes);
            method.GetILGenerator().Emit(OpCodes.Ret);
            Assert.Equal(-1, ILMethod.GetCodeSize(method));
            Assert.Throws<InvalidOperationException>(() => ILMethod.Read(method));

            var raw = new DynamicMethod("raw", typeof(void), Type.EmptyTypes);
            var info = raw.GetDynamicILInfo();
            info.SetCode(new byte[] { 0x2a }, 1);
            info.SetLocalSignature(new byte[] { 0x07, 0x00 });
            raw.CreateDelegate<Action>();
            Assert.Throws<NotSupportedException>(() => ILMethod.Read(raw));
        }
    }
}

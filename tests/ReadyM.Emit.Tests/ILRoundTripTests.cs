using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using ReadyM.Emit.Compile;
using ReadyM.Emit.Decompile;
using Xunit;

namespace ReadyM.Emit.Tests;

public class ILRoundTripTests
{
    private static int Constant() => 12345;
    private static T Identity<T>(T value) => value;

    [Fact]
    public void CanInspectAndChangeConstantWithoutChangingSource()
    {
        var source = ((Func<int>)Constant).Method;
        var body = ILMethod.Read(source);
        var index = 0;
        while (index < body.body.GetInstrCount() && body.body.GetInstr(index).opcode != OpCodes.Ldc_I4)
            index++;

        Assert.True(index < body.body.GetInstrCount());
        Assert.Equal(12345, body.body.GetInstr(index).intValue);
        body.body.SetInstr(index, InstructionStruct.Ldc_I4(67890));
        var emitted = body.Emit("changed", source.Module).CreateDelegate<Func<int>>();
        Assert.Equal(67890, emitted());
        Assert.Equal(12345, Constant());
        Assert.Equal(source.GetMethodBody().GetILAsByteArray().Length, ILMethod.GetCodeSize(source));
    }

    [Fact]
    public void EmittedSignatureIncludesReceiver()
    {
        var original = typeof(string).GetMethod(nameof(string.StartsWith), new[] { typeof(char) });
        var copy = ILMethod.Read(original).Emit("startsWith", original.Module)
            .CreateDelegate<Func<string, char, bool>>();
        Assert.True(copy("abc", 'a'));
        Assert.False(copy("abc", 'c'));
    }

    [Fact]
    public void ClosedGenericMethodKeepsItsSignature()
    {
        var source = ((Func<int, int>)Identity<int>).Method;
        var copy = ILMethod.Read(source).Emit("copy", source.Module).CreateDelegate<Func<int, int>>();
        Assert.Equal(42, copy(42));
    }

    [Fact]
    public void RejectsOpenGenericMethod()
    {
        var open = ((Func<int, int>)Identity<int>).Method.GetGenericMethodDefinition();
        Assert.Throws<NotSupportedException>(() => ILMethod.Read(open));
    }

    [Fact]
    public void CanRebindCompiledCodeToAnotherClosure()
    {
        static Func<int, int> Add(int n) => ((Expression<Func<int, int>>)(x => x + n)).Compile();
        var original = Add(2);
        var method = original.Method;
        var copy = ILMethod.Read(method).Emit("rebound", method.Module)
            .CreateDelegate<Func<int, int>>(Add(12).Target);
        Assert.Equal(42, original(40));
        Assert.Equal(52, copy(40));
        Assert.True(ILMethod.GetCodeSize(method) > 0);
    }

    [Fact]
    public void NullLocalCannotAliasSlotZero()
    {
        var first = new ILBody().AddLocalVar(new TypeStruct(typeof(int)));
        Assert.NotEqual(first, LocalVarHandle.Null);
    }

    [Fact]
    public void RejectsMismatchedDelegateBeforeEmitting()
    {
        var body = ILMethod.Read(((Func<int, int>)Identity<int>).Method);
        Assert.Throws<ArgumentException>(() =>
            ReflectionWriter.WriteMethod<Func<string, int>>("invalid", body, GetType().Module));
    }

    [Fact]
    public void RejectsMismatchedReturnTypeBeforeEmitting()
    {
        var body = ILMethod.Read(((Func<int>)Constant).Method);
        Assert.Throws<ArgumentException>(() =>
            ReflectionWriter.WriteDynamicMethod("invalid", typeof(string), Type.EmptyTypes, body, GetType().Module));
    }

    [Fact]
    public void DoesNotReorderExceptionHandlersToFitPhysicalLayout()
    {
        var method = new ILMethod(null, null);
        var body = method.body;
        var done = body.AddLabel();
        var start = body.AddInstr(InstructionStruct.Leave(done));
        var first = body.AddInstr(InstructionStruct.Pop());
        body.AddInstr(InstructionStruct.Leave(done));
        var second = body.AddInstr(InstructionStruct.Pop());
        body.AddInstr(InstructionStruct.Leave(done));
        body.SetOffset(done, body.AddInstr(InstructionStruct.Ret()));
        void Catch(Type type, LabelHandle from, LabelHandle to) => body.AddExcClause(new ExcClauseStruct
        {
            tryLabel = start, tryEndLabel = first, handlerLabel = from, handlerEndLabel = to,
            catchType = new TypeStruct(type), flags = ExceptionHandlingClauseOptions.Clause
        });
        Catch(typeof(ArgumentException), second, done);
        Catch(typeof(Exception), first, second);

        Assert.Throws<NotSupportedException>(() =>
            ReflectionWriter.WriteMethod<Action>("handlers", method, GetType().Module));
    }
}

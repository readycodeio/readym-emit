using System;
using ReadyM.Emit.Compile;
using Xunit;

namespace ReadyM.Emit.Tests
{
    public class ILMethodTests
    {
        [Fact]
        public void TestSimpleAddInstr()
        {
            var ilMethod = new ILMethod(null, null);
            var body = ilMethod.body;

            var i = body.AddLocalVar(new TypeStruct(typeof(int)));
            var result = body.AddLocalVar(new TypeStruct(typeof(string)));

            body.AddInstr(InstructionStruct.Ldstr("abc"));
            body.AddInstr(InstructionStruct.Stloc(result));

            var beginLoop = body.AddLabel();
            body.AddInstr(InstructionStruct.Br(beginLoop));

            var x = body.AddInstr(InstructionStruct.Ldloc(result));
            body.SetOffset(beginLoop, x);
            body.AddInstr(InstructionStruct.Ldstr("b"));
            body.AddInstr(
                InstructionStruct.Call(
                    typeof(string),
                    nameof(string.Concat),
                    new[]
                    {
                        typeof(string),
                        typeof(string),
                    }
                )
            );
            body.AddInstr(InstructionStruct.Stloc(result));

            body.AddInstr(InstructionStruct.Ldloc(i));
            body.AddInstr(InstructionStruct.Ldc_I4(1));
            body.AddInstr(InstructionStruct.Add());
            body.AddInstr(InstructionStruct.Stloc(i));

            body.AddInstr(InstructionStruct.Ldloc(i));
            body.AddInstr(InstructionStruct.Ldc_I4(10));
            body.AddInstr(InstructionStruct.Blt(beginLoop));

            body.AddInstr(InstructionStruct.Ldloc(result));
            body.AddInstr(InstructionStruct.Ret());

            var dynMethod = ReflectionWriter.WriteDynamicMethod("Abc", typeof(string), Type.EmptyTypes, ilMethod, GetType().Module);
            var actualResult = dynMethod.Invoke(null, null);

            Assert.IsType<string>(actualResult);
            Assert.Equal("abc" + new string('b', 10), actualResult);
        }

        [Fact]
        public void TestInsertInstr()
        {
            var ilMethod = new ILMethod(null, null);
            var body = ilMethod.body;

            var result = body.AddLocalVar(new TypeStruct(typeof(string)));

            var x = body.AddInstr(InstructionStruct.Ldstr("def"));
            body.AddInstr(
                InstructionStruct.Call(
                    typeof(string),
                    nameof(string.Concat),
                    new[]
                    {
                        typeof(string),
                        typeof(string),
                    }
                )
            );
            body.AddInstr(InstructionStruct.Stloc(result));
            body.AddInstr(InstructionStruct.Ldloc(result));

            var y = body.AddLabel();
            body.AddInstr(InstructionStruct.Br(y));
            body.AddInstr(InstructionStruct.Newobj(typeof(InvalidOperationException).GetConstructor(Type.EmptyTypes)));
            body.AddInstr(InstructionStruct.Throw());
            var ret = body.AddInstr(InstructionStruct.Ret());
            body.SetOffset(y, ret);

            body.AddBefore(x, InstructionStruct.Ldstr("abc"));

            var dynMethod = ReflectionWriter.WriteDynamicMethod("Abc", typeof(string), Type.EmptyTypes, ilMethod, GetType().Module);
            var actualResult = dynMethod.Invoke(null, null);

            Assert.IsType<string>(actualResult);
            Assert.Equal("abcdef", actualResult);
        }

        [Fact]
        public void TestInsertInstrLateSetOffset()
        {
            var ilMethod = new ILMethod(null, null);
            var body = ilMethod.body;

            var result = body.AddLocalVar(new TypeStruct(typeof(string)));

            var x = body.AddInstr(InstructionStruct.Ldstr("def"));
            body.AddInstr(
                InstructionStruct.Call(
                    typeof(string),
                    nameof(string.Concat),
                    new[]
                    {
                        typeof(string),
                        typeof(string),
                    }
                )
            );
            body.AddInstr(InstructionStruct.Stloc(result));
            body.AddInstr(InstructionStruct.Ldloc(result));

            var y = body.AddLabel();
            body.AddInstr(InstructionStruct.Br(y));
            body.AddInstr(InstructionStruct.Newobj(typeof(InvalidOperationException).GetConstructor(Type.EmptyTypes)));
            body.AddInstr(InstructionStruct.Throw());
            var ret = body.AddInstr(InstructionStruct.Ret());

            body.AddBefore(x, InstructionStruct.Ldstr("abc"));
            body.SetOffset(y, ret);

            var dynMethod = ReflectionWriter.WriteDynamicMethod("Abc", typeof(string), Type.EmptyTypes, ilMethod, GetType().Module);
            var actualResult = dynMethod.Invoke(null, null);

            Assert.IsType<string>(actualResult);
            Assert.Equal("abcdef", actualResult);
        }

        [Fact]
        public void TestInsertInstrNoSetOffset()
        {
            var ilMethod = new ILMethod(null, null);
            var body = ilMethod.body;

            var result = body.AddLocalVar(new TypeStruct(typeof(string)));

            var x = body.AddInstr(InstructionStruct.Ldstr("def"));
            body.AddInstr(
                InstructionStruct.Call(
                    typeof(string),
                    nameof(string.Concat),
                    new[]
                    {
                        typeof(string),
                        typeof(string),
                    }
                )
            );
            body.AddInstr(InstructionStruct.Stloc(result));
            body.AddInstr(InstructionStruct.Ldloc(result));

            var y = body.AddLabel();
            body.AddInstr(InstructionStruct.Br(y));
            body.AddInstr(InstructionStruct.Newobj(typeof(InvalidOperationException).GetConstructor(Type.EmptyTypes)));
            body.AddInstr(InstructionStruct.Throw());
            body.AddInstr(InstructionStruct.Ret());

            body.AddBefore(x, InstructionStruct.Ldstr("abc"));

            Assert.Throws<InvalidOperationException>(
                () => ReflectionWriter.WriteDynamicMethod("Abc", typeof(string), Type.EmptyTypes, ilMethod, GetType().Module)
            );
        }
    }
}

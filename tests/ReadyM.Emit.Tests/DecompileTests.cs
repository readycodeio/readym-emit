using ReadyM.Emit.Tests.Shared;
using System.Reflection;
using ReadyM.Emit.Decompile;
using Xunit;

namespace ReadyM.Emit.Tests
{
    [Trait("Category", "Emit")]
    [Trait("Category", "Decompiler")]
    public class DecompileTests
    {
        [Fact]
        public void TestSimple1()
        {
            var ilMethod = new ILMethod(null, null);
            var method = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple1),
                BindingFlags.Static | BindingFlags.Public
            );
            ILDecompiler.ReadMethod(ilMethod, method);

#if DEBUG
            var label6 = ilMethod.body.GetOffsetLabel(6);
            InstrAssert.Equal(ilMethod.body, new[]
            {
                InstructionStruct.Nop(),
                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Add(),
                InstructionStruct.Stloc_0(),
                InstructionStruct.Br_S(label6),
                InstructionStruct.Ldloc_0(),
                InstructionStruct.Ret(),
            });
#else
            InstrAssert.Equal(ilMethod.body, new[]
            {
                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Add(),
                InstructionStruct.Ret(),
            });
#endif
        }

        [Fact]
        public void TestSimple2WithLocal()
        {
            var ilMethod = new ILMethod(null, null);
            var method = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple2),
                BindingFlags.Static | BindingFlags.Public
            );
            ILDecompiler.ReadMethod(ilMethod, method);

            var lv0 = ilMethod.body.GetLocalVar(0);
            var lv1 = ilMethod.body.GetLocalVar(1);
            Assert.Equal(typeof(int), ilMethod.body.GetLocalVarType(lv0).ToType(out var param0Attrs));
            Assert.Equal(ParameterAttributes.None, param0Attrs);
            Assert.Equal(typeof(int), ilMethod.body.GetLocalVarType(lv1).ToType(out var param1Attrs));
            Assert.Equal(ParameterAttributes.None, param1Attrs);

#if DEBUG
            var label6 = ilMethod.body.GetOffsetLabel(6);
            var label16 = ilMethod.body.GetOffsetLabel(16);
            var label25 = ilMethod.body.GetOffsetLabel(25);
            Assert.Equal(6, ilMethod.body.GetLabelOffset(label6));
            Assert.Equal(16, ilMethod.body.GetLabelOffset(label16));
            Assert.Equal(25, ilMethod.body.GetLabelOffset(label25));

            InstrAssert.Equal(ilMethod.body, new[]
            {
                InstructionStruct.Nop(),
                InstructionStruct.Ldarg_0(),
                InstructionStruct.Stloc_0(),
                InstructionStruct.Ldc_I4_0(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Br_S(label16),
                InstructionStruct.Nop(),
                InstructionStruct.Ldarg_0(), // Offset: 6
                InstructionStruct.Ldloc_0(),
                InstructionStruct.Mul(),
                InstructionStruct.Starg_S(0),
                InstructionStruct.Nop(),
                InstructionStruct.Ldloc_1(),
                InstructionStruct.Ldc_I4_1(),
                InstructionStruct.Add(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Ldloc_1(), // Offset: 16
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Clt(),
                InstructionStruct.Stloc_2(),
                InstructionStruct.Ldloc_2(),
                InstructionStruct.Brtrue_S(label6),
                InstructionStruct.Ldarg_0(),
                InstructionStruct.Stloc_3(),
                InstructionStruct.Br_S(label25),
                InstructionStruct.Ldloc_3(),
                InstructionStruct.Ret(),
            });
#else
            var label5 = ilMethod.body.GetOffsetLabel(5);
            var label13 = ilMethod.body.GetOffsetLabel(13);
            Assert.Equal(5, ilMethod.body.GetLabelOffset(label5));
            Assert.Equal(13, ilMethod.body.GetLabelOffset(label13));

            InstrAssert.Equal(ilMethod.body, new[]
            {
                InstructionStruct.Ldarg_0(),
                InstructionStruct.Stloc_0(),
                InstructionStruct.Ldc_I4_0(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Br_S(label13),
                InstructionStruct.Ldarg_0(), // Offset: 5
                InstructionStruct.Ldloc_0(),
                InstructionStruct.Mul(),
                InstructionStruct.Starg_S(0),
                InstructionStruct.Ldloc_1(),
                InstructionStruct.Ldc_I4_1(),
                InstructionStruct.Add(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Ldloc_1(), // Offset: 13
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Blt_S(label5),
                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ret(),
            });
#endif
        }

        [Fact]
        public void TestSimple3WithRecur()
        {
            var ilMethod = new ILMethod(null, null);
            var method = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple3),
                BindingFlags.Static | BindingFlags.Public
            );
            ILDecompiler.ReadMethod(ilMethod, method);
            var square = typeof(StaticExample).GetMethod(nameof(StaticExample.Sqr));

#if DEBUG
            var label10 = ilMethod.body.GetOffsetLabel(10);
            var label19 = ilMethod.body.GetOffsetLabel(19);
            var label35 = ilMethod.body.GetOffsetLabel(35);
            var label45 = ilMethod.body.GetOffsetLabel(45);
            Assert.Equal(10, ilMethod.body.GetLabelOffset(label10));
            Assert.Equal(19, ilMethod.body.GetLabelOffset(label19));
            Assert.Equal(35, ilMethod.body.GetLabelOffset(label35));
            Assert.Equal(45, ilMethod.body.GetLabelOffset(label45));

            InstrAssert.Equal(ilMethod.body, new[]
            {
                InstructionStruct.Nop(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_0(),
                InstructionStruct.Ceq(),
                InstructionStruct.Stloc_0(),
                InstructionStruct.Ldloc_0(),
                InstructionStruct.Brfalse_S(label10),

                InstructionStruct.Ldc_I4_1(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Br_S(label45),

                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_1(),
                InstructionStruct.Ceq(),
                InstructionStruct.Stloc_2(),
                InstructionStruct.Ldloc_2(),
                InstructionStruct.Brfalse_S(label19),

                InstructionStruct.Ldarg_1(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Br_S(label45),

                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_2(),
                InstructionStruct.Rem(),
                InstructionStruct.Ldc_I4_0(),
                InstructionStruct.Ceq(),
                InstructionStruct.Stloc_3(),
                InstructionStruct.Ldloc_3(),
                InstructionStruct.Brfalse_S(label35),

                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_2(),
                InstructionStruct.Div(),
                InstructionStruct.Call(method),
                InstructionStruct.Call(square),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Br_S(label45),

                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_2(),
                InstructionStruct.Div(),
                InstructionStruct.Call(method),
                InstructionStruct.Call(square),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Mul(),
                InstructionStruct.Stloc_1(),
                InstructionStruct.Br_S(label45),

                InstructionStruct.Ldloc_1(),
                InstructionStruct.Ret(),
            });
#else
            var label4 = ilMethod.body.GetOffsetLabel(4);
            var label9 = ilMethod.body.GetOffsetLabel(9);
            var label20 = ilMethod.body.GetOffsetLabel(20);
            Assert.Equal(4, ilMethod.body.GetLabelOffset(label4));
            Assert.Equal(9, ilMethod.body.GetLabelOffset(label9));
            Assert.Equal(20, ilMethod.body.GetLabelOffset(label20));

            InstrAssert.Equal(ilMethod.body, new[]
            {
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Brtrue_S(label4),

                InstructionStruct.Ldc_I4_1(),
                InstructionStruct.Ret(),

                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_1(),
                InstructionStruct.Bne_Un_S(label9),

                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ret(),

                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_2(),
                InstructionStruct.Rem(),
                InstructionStruct.Brtrue_S(label20),

                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_2(),
                InstructionStruct.Div(),
                InstructionStruct.Call(method),
                InstructionStruct.Call(square),
                InstructionStruct.Ret(),

                InstructionStruct.Ldarg_0(),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Ldc_I4_2(),
                InstructionStruct.Div(),
                InstructionStruct.Call(method),
                InstructionStruct.Call(square),
                InstructionStruct.Ldarg_1(),
                InstructionStruct.Mul(),
                InstructionStruct.Ret(),
            });
#endif
        }
    }
}

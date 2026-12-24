using System;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using ReadyM.Emit.Compile;
using ReadyM.Emit.Decompile;
using Xunit;
using MethodAttributes = Mono.Cecil.MethodAttributes;
using TypeAttributes = Mono.Cecil.TypeAttributes;

namespace ReadyM.Emit.Tests
{
    [Trait("Category", "Emit")]
    [Trait("Category", "MonoCecilWriter")]
    public class MonoCecilWriterTests
    {
        [Fact]
        public void TestSimple3WithRecur()
        {
            var method = new ILMethod(null, null);
            ILDecompiler.ReadMethod(method, typeof(StaticExample).GetMethod(nameof(StaticExample.Simple3)));

            var copy = Compile<Func<int, int, int>>(method);
            Assert.Equal(StaticExample.Simple3(2, 13), copy(2, 13));
        }

        [Fact]
        public void WritesLocalVariablesAndArgumentStores()
        {
            var method = new ILMethod(null, null);
            ILDecompiler.ReadMethod(method, typeof(StaticExample).GetMethod(nameof(StaticExample.Simple2)));

            var copy = Compile<Func<int, int, int>>(method);
            Assert.Equal(StaticExample.Simple2(2, 13), copy(2, 13));
        }

        [Fact]
        public void ImportsExternalFields()
        {
            var method = new ILMethod(null, null);
            method.body.AddInstr(InstructionStruct.Ldsfld(typeof(string).GetField(nameof(string.Empty))));
            method.body.AddInstr(InstructionStruct.Ret());

            var copy = Compile<Func<string>>(method);
            Assert.Equal(string.Empty, copy());
        }

        [Fact]
        public void SwitchPreservesDistinctAndRepeatedTargets()
        {
            var method = new ILMethod(null, null);
            var body = method.body;
            body.AddParam(new TypeStruct(typeof(int)));
            var first = body.AddLabel();
            var second = body.AddLabel();
            body.AddInstr(InstructionStruct.Ldarg_0());
            body.AddInstr(InstructionStruct.Switch(new[] { first, second, first }));
            body.AddInstr(InstructionStruct.Ldc_I4_M1());
            body.AddInstr(InstructionStruct.Ret());
            body.SetOffset(first, body.AddInstr(InstructionStruct.Ldc_I4_1()));
            body.AddInstr(InstructionStruct.Ret());
            body.SetOffset(second, body.AddInstr(InstructionStruct.Ldc_I4_2()));
            body.AddInstr(InstructionStruct.Ret());

            var copy = Compile<Func<int, int>>(method);
            Assert.Equal(1, copy(0));
            Assert.Equal(2, copy(1));
            Assert.Equal(1, copy(2));
            Assert.Equal(-1, copy(3));
        }

        [Fact]
        public void WidensShortBranchAcrossInsertedInstructions()
        {
            var method = new ILMethod(null, null);
            var body = method.body;
            var target = body.AddLabel();
            var jump = body.AddInstr(InstructionStruct.Br_S(target));
            body.SetOffset(target, body.AddInstr(InstructionStruct.Ldc_I4_1()));
            body.AddInstr(InstructionStruct.Ret());
            for (var i = 0; i < 128; i++)
                body.AddAfter(jump, InstructionStruct.Nop());

            var copy = Compile<Func<int>>(method);
            var bytes = copy.Method.GetMethodBody().GetILAsByteArray();
            Assert.Equal((byte)System.Reflection.Emit.OpCodes.Br.Value, bytes[0]);
            Assert.Equal(1, copy());
        }

        [Fact]
        public void InstanceTargetUsesImplicitReceiver()
        {
            var method = new ILMethod(null, null);
            var body = method.body;
            body.HasThis = true;
            body.AddParam(new TypeStruct(typeof(object)));
            body.AddParam(new TypeStruct(typeof(int)));
            body.AddInstr(InstructionStruct.Ldarg(0));
            body.AddInstr(InstructionStruct.Pop());
            body.AddInstr(InstructionStruct.Ldarg(1));
            body.AddInstr(InstructionStruct.Ret());

            using var module = ModuleDefinition.CreateModule("Example", ModuleKind.Dll);
            var type = new TypeDefinition("Example", "ExampleType", TypeAttributes.Public, module.TypeSystem.Object);
            module.Types.Add(type);
            var target = new MethodDefinition("Copy", MethodAttributes.Public, module.TypeSystem.Int32);
            type.Methods.Add(target);

            MonoCecilWriter.WriteMethod(target, method);

            Assert.Same(target.Body.ThisParameter, target.Body.Instructions[0].Operand);
            Assert.Same(Assert.Single(target.Parameters), target.Body.Instructions[2].Operand);

            var copy = Compile<Func<object, int, int>>(method);
            Assert.Equal(17, copy(new object(), 17));
        }

        private static int Divide(int value)
        {
            try
            {
                return 42 / value;
            }
            catch (DivideByZeroException)
            {
                return -1;
            }
        }

        [Fact]
        public void PreservesCatchRegion()
        {
            var method = new ILMethod(null, null);
            ILDecompiler.ReadMethod(method, typeof(MonoCecilWriterTests).GetMethod(
                nameof(Divide), BindingFlags.Static | BindingFlags.NonPublic));

            var copy = Compile<Func<int, int>>(method);
            Assert.Equal(21, copy(2));
            Assert.Equal(-1, copy(0));
        }

        [Fact]
        public void InitializesLocals()
        {
            var method = new ILMethod(null, null);
            var local = method.body.AddLocalVar(new TypeStruct(typeof(int)));
            method.body.AddLocalVar(new TypeStruct(typeof(string)), pinned: true);
            method.body.AddInstr(InstructionStruct.Ldloc(local));
            method.body.AddInstr(InstructionStruct.Ret());

            var copy = Compile<Func<int>>(method);
            Assert.True(copy.Method.GetMethodBody().InitLocals);
            Assert.True(copy.Method.GetMethodBody().LocalVariables[1].IsPinned);
            Assert.Equal(0, copy());
        }

        [Fact]
        public void PreservesManagedIndirectCallSignature()
        {
            var method = new ILMethod(null, null);
            var intType = new TypeStruct(typeof(int));
            var site = new CallSiteStruct(parameters: [intType], returnType: intType, managed: true);
            method.body.AddInstr(InstructionStruct.Ldc_I4_S(-9));
            method.body.AddInstr(InstructionStruct.Ldftn(typeof(Math).GetMethod(nameof(Math.Abs), new[] { typeof(int) })));
            method.body.AddInstr(InstructionStruct.Calli(site));
            method.body.AddInstr(InstructionStruct.Ret());

            var copy = Compile<Func<int>>(method);
            Assert.Equal(9, copy());
        }

        private static T Compile<T>(ILMethod method) where T : Delegate
        {
            var name = new AssemblyNameDefinition("Example", new Version(1, 0));
            using var assembly = AssemblyDefinition.CreateAssembly(name, "Example", ModuleKind.Dll);
            var module = assembly.MainModule;
            var type = new TypeDefinition("Example", "ExampleType",
                TypeAttributes.Public | TypeAttributes.Sealed, module.TypeSystem.Object);
            module.Types.Add(type);
            var returnType = typeof(T).GetMethod("Invoke").ReturnType;
            var target = new MethodDefinition("Copy", MethodAttributes.Public | MethodAttributes.Static,
                module.ImportReference(returnType));
            type.Methods.Add(target);

            MonoCecilWriter.WriteMethod(target, method);

            using var stream = new MemoryStream();
            assembly.Write(stream);
            var loaded = Assembly.Load(stream.ToArray());
            return loaded.GetType(type.FullName).GetMethod(target.Name).CreateDelegate<T>();
        }
    }
}

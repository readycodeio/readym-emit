using ReadyM.Emit.Tests.Shared;
using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using ReadyM.Emit.Compile;
using ReadyM.Emit.Decompile;
using Xunit;

namespace ReadyM.Emit.Tests
{
    [Trait("Category", "Emit")]
    [Trait("Category", "ReflectionWriter")]
    public class ReflectionWriterTests
    {
        [Fact]
        public void TestSimple1()
        {
            var ilMethod = new ILMethod(null, null);
            var method = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple1),
                BindingFlags.Static | BindingFlags.Public
            );
            Assert.NotNull(method);

            ILDecompiler.ReadMethod(ilMethod, method);
            var expected = StaticExample.Simple1(123, 234);

            var methodCopy = ReflectionWriter.WriteMethod<Func<int, int, int>>(
                "Simple1Compiled",
                ilMethod,
                GetType().Module
            );
            var actual = methodCopy(123, 234);

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void TestSimple2WithLocal()
        {
            var ilMethod = new ILMethod(null, null);
            var methodInfo = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple2),
                BindingFlags.Static | BindingFlags.Public
            );
            Assert.NotNull(methodInfo);

            ILDecompiler.ReadMethod(ilMethod, methodInfo);
            var expected = StaticExample.Simple2(2, 13);

            var methodCopy = ReflectionWriter.WriteMethod<Func<int, int, int>>(
                "Simple2Compiled",
                ilMethod,
                GetType().Module
            );
            var actual = methodCopy(2, 13);

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void TestSaveToDisk()
        {
            var ilMethod = new ILMethod(null, null);
            var methodInfo = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple2),
                BindingFlags.Static | BindingFlags.Public
            );
            Assert.NotNull(methodInfo);

            ILDecompiler.ReadMethod(ilMethod, methodInfo);

            var asmName = new AssemblyName("DynamicAssemblyExample");
            var asmBuilder = new PersistedAssemblyBuilder(asmName, typeof(object).Assembly);
            var moduleBuilder = asmBuilder.DefineDynamicModule(asmName.Name);
            var typeBuilder = moduleBuilder.DefineType("ExampleType", TypeAttributes.Public);
            var methodBuilder = typeBuilder.DefineMethod(
                "Simple2Copy",
                MethodAttributes.Public | MethodAttributes.Static,
                CallingConventions.Standard,
                typeof(int),
                new[] {typeof(int), typeof(int)}
            );

            ReflectionWriter.WriteMethod(methodBuilder, ilMethod);

            typeBuilder.CreateType();

            var path = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.dll");
            try
            {
                asmBuilder.Save(path);
                var loaded = Assembly.Load(File.ReadAllBytes(path));
                var copy = loaded.GetType("ExampleType").GetMethod("Simple2Copy").CreateDelegate<Func<int, int, int>>();
                Assert.Equal(StaticExample.Simple2(2, 13), copy(2, 13));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void TestSimple3WithRecur()
        {
            var ilMethod = new ILMethod(null, null);
            var methodInfo = typeof(StaticExample).GetMethod(
                nameof(StaticExample.Simple3),
                BindingFlags.Static | BindingFlags.Public
            );
            Assert.NotNull(methodInfo);

            ILDecompiler.ReadMethod(ilMethod, methodInfo);
            var expected = StaticExample.Simple3(2, 13);

            var methodCopy = ReflectionWriter.WriteMethod<Func<int, int, int>>(
                "Simple3Compiled",
                ilMethod,
                GetType().Module
            );
            var actual = methodCopy(2, 13);

            Assert.Equal(expected, actual);
        }
    }
}

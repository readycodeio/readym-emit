using System;
using ReadyM.Emit.Compile;
using ReadyM.Emit.Decompile;
using Xunit;

namespace ReadyM.Emit.Tests
{
    public class ClosureTest
    {
        private readonly int x = 234;

        [Fact]
        public void CopiedMethodSharesCapturedState()
        {
            var captured = 123;
            Func<int> increment = () => x + captured++;
            Func<int> read = () => captured;
            var method = new ILMethod(null, null);
            ILDecompiler.ReadMethod(method, increment.Method);
            var copy = ReflectionWriter.WriteDynamicMethod("Increment", typeof(int),
                new[] { increment.Target.GetType() }, method, GetType().Module);
            var invoke = copy.CreateDelegate<Func<int>>(increment.Target);

            Assert.Equal(123, read());
            Assert.Equal(357, invoke());
            Assert.Equal(124, read());
            Assert.Equal(358, increment());
        }
    }
}

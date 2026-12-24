namespace ReadyM.Emit.Tests.Shared
{
    public static class StaticExample
    {
        public static int Simple1(int x, int y)
        {
            return x + y;
        }

        public static int Simple2(int x, int y)
        {
            var xOrig = x;
            for (var i = 0; i < y; i++)
            {
                x *= xOrig;
            }
            return x;
        }

        public static int Sqr(int x)
        {
            return x * x;
        }

        public static int Simple3(int x, int y)
        {
            if (y == 0)
                return 1;
            else if (y == 1)
                return y;
            else if (y % 2 == 0)
                return Sqr(Simple3(x, y / 2));
            else
                return Sqr(Simple3(x, y / 2)) * y;
        }
    }
}

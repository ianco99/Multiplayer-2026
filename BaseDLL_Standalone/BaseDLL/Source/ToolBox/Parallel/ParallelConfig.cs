using System;
using System.Threading.Tasks;

namespace ianco99.ToolBox.Parallel
{
    public static class ParallelConfig
    {
        public const int MIN_PARALLEL_ITEMS = 64;

        public static readonly ParallelOptions Parallel32 = new ParallelOptions { MaxDegreeOfParallelism = 32 };

        public static void For(int count, Action<int> body)
        {
            if (count < MIN_PARALLEL_ITEMS)
            {
                for (int i = 0; i < count; i++)
                {
                    body(i);
                }

                return;
            }

            System.Threading.Tasks.Parallel.For(0, count, Parallel32, body);
        }
    }
}

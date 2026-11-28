using System;

namespace SyncLab
{
    public sealed class SyncLabReport
    {
        private int passedCount;
        private int failedCount;

        public int PassedCount => passedCount;
        public int FailedCount => failedCount;

        public void Check(string suiteName, string checkName, bool hasPassed, string detail)
        {
            if (hasPassed)
            {
                passedCount++;
                Console.WriteLine($"PASS [{suiteName}] {checkName}");
                return;
            }

            failedCount++;
            Console.WriteLine($"FAIL [{suiteName}] {checkName}: {detail}");
        }

        public void Info(string suiteName, string text)
        {
            Console.WriteLine($"     [{suiteName}] {text}");
        }

        public void PrintSummary()
        {
            Console.WriteLine($"SUMMARY: {passedCount} passed, {failedCount} failed");
        }
    }
}

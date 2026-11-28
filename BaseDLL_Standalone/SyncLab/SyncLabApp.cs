using System;
using System.Collections.Generic;
using SyncLab.Suites;

namespace SyncLab
{
    public sealed class SyncLabApp : IDisposable
    {
        private const string UNIT_MODE = "unit";
        private const string ALL_SUITES = "all";

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;

        public SyncLabApp(SyncLabArguments arguments)
        {
            this.arguments = arguments;
            report = new SyncLabReport();
        }

        public int Run()
        {
            if (arguments.Mode == UNIT_MODE)
                RunUnitSuites();
            else
                Console.WriteLine($"Unknown mode {arguments.Mode}");

            report.PrintSummary();
            return report.FailedCount == 0 ? 0 : 1;
        }

        public void Dispose()
        {
        }

        private void RunUnitSuites()
        {
            List<ISyncLabSuite> suites = new List<ISyncLabSuite>
            {
                new PacketFormatSuite(),
                new DeliverySuite(arguments.Seed),
            };

            for (int i = 0; i < suites.Count; i++)
            {
                if (arguments.Suite != ALL_SUITES && arguments.Suite != suites[i].Name)
                    continue;

                suites[i].Run(report);
            }
        }
    }
}

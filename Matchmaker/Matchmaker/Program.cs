namespace Matchmaker
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            MatchmakerArguments arguments = new MatchmakerArguments(args);

            using (MatchmakerApp matchmakerApp = new MatchmakerApp(arguments))
            {
                matchmakerApp.Run();
            }
        }
    }
}

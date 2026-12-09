namespace SyncLab
{
    public static class Program
    {
        public static int Main(string[] arguments)
        {
            using (SyncLabApp app = new SyncLabApp(new SyncLabArguments(arguments)))
            {
                return app.Run();
            }
        }
    }
}

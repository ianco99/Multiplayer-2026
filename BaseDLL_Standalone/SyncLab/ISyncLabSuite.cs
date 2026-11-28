namespace SyncLab
{
    public interface ISyncLabSuite
    {
        string Name { get; }
        void Run(SyncLabReport report);
    }
}

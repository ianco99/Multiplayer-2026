using ianco99.ToolBox.Services;

namespace NetBanana.Sync
{
    public sealed class SnapshotTaker : IService
    {
        public bool IsPersistance => false;

        private ReplicationInbox ReplicationInbox => ServiceProvider.Instance.GetService<ReplicationInbox>();

        public void Init()
        {
        }

        public void LateInit()
        {
        }

        public void Pull(float now)
        {
            ReplicationInbox.Clear();
        }

        public void Push(float now, float deltaTime)
        {
        }
    }
}

using ianco99.ToolBox.Services;

namespace NetBanana.BaseDLL.Object
{
	public class NetworkObject
    {
        private NetworkObjectRegistry NetworkObjectRegistry =>
            ServiceProvider.Instance.GetService<NetworkObjectRegistry>();

        public static uint UNASSIGNED_OBJECT_ID = 0;
        public uint ID;
        public string name;

        private void OnDestroy()
        {
            NetworkObjectRegistry.Unregister(this);
        }
    }
}
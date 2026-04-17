using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.BaseDLL.Events.Metadata;

namespace Network.interfaces
{
    public abstract class MetadataHandler<T> where T : IMetadataEvent
    {
        private NetworkNumberGenerator networkNumberGenerator;
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private byte[] data;
        
        public Dictionary<uint, long> randomRegistry = new Dictionary<uint, long>();

        public MetadataHandler(long seed)
        {
            networkNumberGenerator = new NetworkNumberGenerator(seed);
        }
        internal virtual void Handle<T>(in T messageEvent) where T : IMetadataEvent
        {
            networkNumberGenerator.GetBytes(data);
            long result = BitConverter.ToInt64(data);
            randomRegistry.Add((uint)messageEvent.GetPacketID(), result);
        }
    }
}

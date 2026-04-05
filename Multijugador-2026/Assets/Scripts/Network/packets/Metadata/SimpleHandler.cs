using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using System;
using UnityEngine;

namespace Network.packets
{
    public class SimpleHandler : IMetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public SimpleHandler()
        {
            EventBus.Subscribe<ReceivedSimplePacketEvent>(Handle);
        }

        private void Handle(in ReceivedSimplePacketEvent callback)
        {
            Debug.Log("Received simple packet");
        }
    }
}

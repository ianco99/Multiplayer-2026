using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Factory;
using NetBanana.Packets;
using NetBanana.Sync;
using SyncLab.Models.Events;

namespace SyncLab.Models
{
    [NetworkObject(TYPE_ID)]
    public sealed class LabCubeModel
    {
        public const int TYPE_ID = 900;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        [Net(0, PacketMetadata.Sortable)] private float positionX;
        [Net(1)] private int color;
        [Net(2, PacketMetadata.Important | PacketMetadata.Encrypted)] private string label = string.Empty;
        [Net(3)] private List<int> history = new List<int>();

        public float PositionX => positionX;
        public int Color => color;
        public string Label => label;
        public List<int> History => history;

        public void Move(float deltaX)
        {
            positionX += deltaX;
        }

        public void SetLabel(string label)
        {
            this.label = label;
        }

        [RPC(0, RPCTarget.Authority)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void RequestColor(int newColor)
        {
            color = newColor;
            history.Add(newColor);
            Announce($"color {newColor}");
        }

        [RPC(1, RPCTarget.Everyone)]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Announce(string text)
        {
            EventBus.Raise<LabAnnouncedEvent>(text);
        }
    }
}

using System.Collections.Generic;
using Gameplay;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Packets;
using NetBanana.Reflection;
using UnityEngine;

namespace Testing
{
    public enum TestEntityState
    {
        Idle,
        Running,
        Done
    }

    public class TestNetEntity : MonoBehaviour
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        [Net(1)] public int syncInt;
        [Net(2)] public float syncFloat;
        [Net(3)] public bool syncBool;
        [Net(4)] public string syncString = "hello";
        [Net(5)] public TestEntityState syncEnum;

        [Net(6, PacketMetadata.Simple)]
        public List<TestSyncElement> syncList = new List<TestSyncElement>()
        {
            new TestSyncElement()
        };

        [Net(7)] public Dictionary<int, TestSyncElement> syncDict = new Dictionary<int, TestSyncElement>();

        public uint netId;
        public bool hasNetId;
        public int ownerClientId;
        public int rpcReceivedCount;

        public bool IsMine => ownerClientId == NetworkService.MyClientId;
        public bool CanMutate => NetworkService.CanOriginateSync(ownerClientId);

        void Awake()
        {
            ownerClientId = NetworkSpawnContext.ConsumePendingOwner(NetworkService.MyClientId);
            EventBus.Raise<StartRootEvent>(GetType(), this, ownerClientId);
        }

        public void IncrementInt()
        {
            syncInt++;
        }

        public void AdjustFloat(float delta)
        {
            syncFloat += delta;
        }

        public void ToggleBool()
        {
            syncBool = !syncBool;
        }

        public void CycleEnum()
        {
            int next = ((int)syncEnum + 1) % 3;
            syncEnum = (TestEntityState)next;
        }

        public void AddListElement()
        {
            syncList.Add(new TestSyncElement(syncList.Count));
        }

        public void RemoveListElement()
        {
            if (syncList.Count > 0)
                syncList.RemoveAt(syncList.Count - 1);
        }

        public void AddDictElement()
        {
            int nextKey = syncDict.Count;
            syncDict[nextKey] = new TestSyncElement(nextKey);
        }

        public void RemoveDictElement()
        {
            if (syncDict.Count == 0)
                return;

            int lastKey = syncDict.Count - 1;
            syncDict.Remove(lastKey);
        }

        public void FirePingRpc()
        {
            PingAll();
        }

        public void FireFlashRpc()
        {
            FlashAll();
        }

        [RPC(10)]
        private void PingAll()
        {
            rpcReceivedCount++;
        }

        [RPC(11)]
        private void FlashAll()
        {
            rpcReceivedCount++;
        }
    }
}

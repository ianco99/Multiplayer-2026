using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.Packets;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gameplay
{
    public class LocalInventory : MonoBehaviour
    {
        public static LocalInventory Instance { get; private set; }

        private static Dictionary<int, int> _serverInventory = new Dictionary<int, int>();

        private int _currentItem = -1;
        private NetPlayerCar _myCar;

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private void Awake()
        {
            Instance = this;
        }

        public static bool ServerHasItem(int clientId)
        {
            return _serverInventory.ContainsKey(clientId) && _serverInventory[clientId] >= 0;
        }

        public static void ServerClearItem(int clientId)
        {
            _serverInventory[clientId] = -1;
        }

        public static void ServerSetItem(int clientId, int itemType)
        {
            _serverInventory[clientId] = itemType;
        }

        public void RegisterMyCar(NetPlayerCar car)
        {
            _myCar = car;
        }

        public void SetItem(int itemType)
        {
            _currentItem = itemType;
        }

        public int CurrentItem => _currentItem;

        private void Update()
        {
            if (_currentItem < 0) return;
            if (!Input.GetKeyDown(KeyCode.Space)) return;
            if (_myCar == null) return;

            Vector3 pos = _myCar.transform.position;
            float yaw = _myCar.transform.eulerAngles.y;

            NetUseItem msg = new NetUseItem();
            msg.itemType = _currentItem;
            msg.posX = pos.x;
            msg.posY = pos.y;
            msg.posZ = pos.z;
            msg.yaw = yaw;

            NetworkPacket packet = NetworkService.CustomPacket(
                new PacketType(NetUseItem.ID),
                PacketMetadata.Critical,
                NetworkService.MyClientId,
                msg.Serialize());
            NetworkService.SendToServer(packet);
            _currentItem = -1;
        }
    }
}

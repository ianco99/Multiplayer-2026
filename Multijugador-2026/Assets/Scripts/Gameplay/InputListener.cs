using System;
using Network;
using Network.Packets;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputListener : MonoBehaviourSingleton<InputListener>
{
    public GameObject player;

    public void Move(InputAction.CallbackContext context)
    {
         if (!context.performed)
             return;
        
        if(!player)
            return;


        Vector2 input = context.ReadValue<Vector2>();
        byte[] datinha = BitConverter.GetBytes(input.x);
        byte[] dataSet = BitConverter.GetBytes(input.y);
        byte[] one = datinha;
        byte[] two = dataSet;
        byte[] combined = new byte[one.Length + two.Length];

        for (int i = 0; i < combined.Length; ++i)
        {
            combined[i] = i < one.Length ? one[i] : two[i - one.Length];
        }

        Debug.Log("AYUDAME LOCO " + input);


        PacketMetadata data;
        if (input.x > 0)
        {
            data = PacketMetadata.Simple;
            NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
            ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
        }
        if (input.x < 0)
        {
            data = PacketMetadata.Critical;
            NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
            ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
        }
        if (input.y > 0)
        {
            data = PacketMetadata.Important;
            NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
            ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
        }
        if (input.y < 0)
        {
            data = PacketMetadata.Sortable;
            NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeAcknowledge, data, 0, 0, 20, new byte[0], 0, 0);
            ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
        }
        if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            data = PacketMetadata.ImportantSortable;
            NetworkPacket packet = new NetworkPacket(false, PacketType.HandshakeClient, data, 0, 0, 20, new byte[0], 0, 0);
            ServerManager.Instance.Broadcast(packet.SerializePacket(new byte[0]));
        }

        //player.transform.position += new Vector3(input.x, 0, input.y);
    }
}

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

        //player.transform.position += new Vector3(input.x, 0, input.y);
    }
}

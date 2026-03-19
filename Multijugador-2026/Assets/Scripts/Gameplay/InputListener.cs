using System;
using Network;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputListener : MonoBehaviourSingleton<InputListener>
{
    public GameObject player;
    void Update()
    {
        
    }

    public void Move(InputAction.CallbackContext context)
    {
        // if (!ClientManager.Instance.Initialized || !ServerManager.Instance.Initialized)
        //     return;
        //
         if (!context.performed)
             return;
        
        if(!player)
            return;
        
        Vector2 input = context.ReadValue<Vector2>();
        byte[] data = BitConverter.GetBytes(input.x);
        byte[] dataSet = BitConverter.GetBytes(input.y);
        byte[] one = data;
        byte[] two = dataSet;
        byte[] combined = new byte[one.Length + two.Length];

        for (int i = 0; i < combined.Length; ++i)
        {
            combined[i] = i < one.Length ? one[i] : two[i - one.Length];
        }
        
        ClientManager.Instance.SendToServer(combined);
        Debug.Log("INPUTTING " + input);
        //player.transform.position += new Vector3(input.x, 0, input.y);
    }
}

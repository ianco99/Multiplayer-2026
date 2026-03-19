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
        // if (!context.performed)
        //     return;
        
        if(!player)
            return;
        
        
        Vector2 input = context.ReadValue<Vector2>();
        Debug.Log("INPUTTING " + input);
        player.transform.position += new Vector3(input.x, 0, input.y);
    }
}

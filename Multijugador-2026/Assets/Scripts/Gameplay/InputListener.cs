using Network;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputListener : MonoBehaviour
{
    public GameObject player;
    void Update()
    {
        
    }

    public void Move(InputAction.CallbackContext context)
    {
        if(ClientManager.Instance.Initialized)
            return;
        if (ServerManager.Instance.Initialized)
            return;

        if (!context.performed)
            return;
        
        Vector2 input = context.ReadValue<Vector2>();
        player.transform.position += new Vector3(input.x, 0, input.y);
    }
}

using Gameplay;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

public class NetworkTesting : MonoBehaviour
{
    NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
        {
            Debug.LogError("[KEY G] Sending Spawn Request");

            NetworkService.SpawnRequestPacket(0, System.Numerics.Vector3.One * 5, System.Numerics.Quaternion.Identity);
        }

        if (Input.GetKeyDown(KeyCode.H))
        {
            Debug.LogError("[KEY H] Sending Sortable");
            NetworkService.SortablePacket();
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            Debug.LogError("[KEY V] Sending Important");
            NetworkService.ImportantPacket();
        }

        if (Input.GetKeyDown(KeyCode.B))
        {
            Debug.LogError("[KEY B] Sending ImportantSortable");
            NetworkService.ImportantSortablePacket();
        }

        if (Input.GetKeyDown(KeyCode.N))
        {
            Debug.LogError("[KEY N] Sending Critical");
            NetworkService.CriticalPacket();
        }

        if (Input.GetKeyDown(KeyCode.M))
        {
            Debug.LogError("[KEY M] Sending CriticalEncrypted");
            NetworkService.CriticalEncryptedPacket();
        }

        if (Input.GetKeyDown(KeyCode.L))
        {
            NetworkConsole.VerboseLogging = !NetworkConsole.VerboseLogging;
            Debug.Log("[KEY L] Verbose network logging: " + NetworkConsole.VerboseLogging);
        }
    }
}
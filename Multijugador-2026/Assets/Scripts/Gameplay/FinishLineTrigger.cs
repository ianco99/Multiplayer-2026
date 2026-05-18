using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Gameplay
{
    public class FinishLineTrigger : MonoBehaviour
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private void OnTriggerEnter(Collider other)
        {
            if (!NetworkService.IsServer) return;
            NetPlayerCar car = other.GetComponentInParent<NetPlayerCar>();
            if (car == null) return;
            if (RaceManager.Instance != null)
                RaceManager.Instance.OnCarCrossedFinishLine(car.NetworkId);
        }
    }
}

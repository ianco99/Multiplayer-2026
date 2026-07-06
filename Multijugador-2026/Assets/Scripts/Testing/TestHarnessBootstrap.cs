using Gameplay;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

namespace Testing
{
    public sealed class TestHarnessBootstrap : MonoBehaviour
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        void Awake()
        {
            ServiceProvider.Instance.AddService<NetworkService>(new NetworkService());
            NetworkService.Init();
            NetworkService.LateInit();
            new NetworkConsole();
        }

        void Update()
        {
            NetworkService.Tick(Time.deltaTime);
        }

        void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<NetworkService>())
                return;

            NetworkService.Dispose();
            ServiceProvider.Instance.ClearAllServices();
        }
    }
}

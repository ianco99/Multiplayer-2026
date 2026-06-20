using HarmonyLib;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Logs;
using System.Reflection;

namespace NetBanana.Reflection
{
    internal class RPCMapper : IService
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public bool IsPersistance => true;

        private Harmony harmony;
        private HarmonyMethod harmonyBuffer;

        internal RPCMapper()
        {
            harmony = new Harmony("RPC Hooks");

            EventBus.Subscribe<StartRootEvent>(MapRPCs);
        }

        internal void MapRPCs(in StartRootEvent startRootEvent)
        {
            MethodInfo[] methods = startRootEvent.rootType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            foreach (MethodInfo method in methods)
            {
                if (method.GetCustomAttribute<RPCAttribute>() != null && method.ReturnType == typeof(void) && method.GetParameters().Length == 0)
                {
                    NetBananaConsole.Log($"Mapping RPC: {method.Name} in {startRootEvent.rootType.Name}");
                    harmonyBuffer = new HarmonyMethod(AccessTools.Method(typeof(RPCUtility), nameof(RPCUtility.PostSyncInstanceMethod)));
                    
                    harmony.Patch(method, postfix: harmonyBuffer);
                }
            }

        }
    }
}

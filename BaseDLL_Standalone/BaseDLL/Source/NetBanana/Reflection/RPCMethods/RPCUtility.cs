using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Logs;
using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Reflection
{
    internal static class RPCUtility
    {
        private static NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private static SnapshotTaker SnapshotTaker => ServiceProvider.Instance.GetService<SnapshotTaker>();

        internal static bool SuppressSend = false;

        internal static void PostSyncInstanceMethod(object __instance, MethodBase __originalMethod, object[] __args)
        {
            if (SuppressSend)
                return;

            RPCAttribute attribute = __originalMethod.GetCustomAttribute<RPCAttribute>();

            if (attribute == null)
                return;

            if (!SnapshotTaker.TryGetInstancePath(__instance, out List<int> path))
            {
                NetBananaConsole.Error($"RPC: instance for {__originalMethod.Name} is not reachable from any root");
                return;
            }

            int ownerId = SnapshotTaker.GetRootOwner(path[0]);

            if (!NetworkService.CanOriginateSync(ownerId))
                return;

            byte[] arguments = RPCArgumentSerializer.Serialize(__args, __originalMethod.GetParameters());

            NetworkService.SendRPCInvoke(path, attribute.id, arguments, attribute.metadata);
        }

        internal static void PostSyncStaticMethod(MethodBase __originalMethod, object[] __args)
        {
            if (SuppressSend)
                return;

            RPCAttribute attribute = __originalMethod.GetCustomAttribute<RPCAttribute>();

            if (attribute == null)
                return;

            if (!NetworkService.CanOriginateSync(-1))
                return;

            byte[] arguments = RPCArgumentSerializer.Serialize(__args, __originalMethod.GetParameters());

            NetworkService.SendRPCInvoke(new List<int>(), attribute.id, arguments, attribute.metadata);
        }
    }
}

using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Logs;
using System.Reflection;

namespace NetBanana.Reflection
{
    internal static class RPCUtility
    {
        private static NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        internal static void PostSyncInstanceMethod(object __instance, MethodBase __originalMethod)
        {
            NetBananaConsole.Error($"RPC Method called: {__originalMethod.Name} in {__originalMethod.DeclaringType.Name} on instance {__instance}");
            NetworkService.SendSyncMethod();
        }

        internal static void PostSyncStaticMethod()
        {
            
        }
    }
}

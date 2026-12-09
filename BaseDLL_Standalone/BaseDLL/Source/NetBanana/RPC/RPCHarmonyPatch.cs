using System.Reflection;
using ianco99.ToolBox.Services;

namespace NetBanana.RPC
{
    internal static class RPCHarmonyPatch
    {
        private static RPCMapper RPCMapper => ServiceProvider.Instance.GetService<RPCMapper>();

        public static bool Prefix(object __instance, MethodBase __originalMethod, object[] __args)
        {
            return RPCMapper.OnLocalInvocation(__instance, __originalMethod, __args);
        }
    }
}

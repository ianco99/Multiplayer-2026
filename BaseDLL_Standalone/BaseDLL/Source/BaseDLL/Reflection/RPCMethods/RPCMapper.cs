using HarmonyLib;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Logs;
using NetBanana.Reflection.Events;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Reflection
{
    internal class RPCMapper : IService
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        SnapshotTaker SnapshotTaker => ServiceProvider.Instance.GetService<SnapshotTaker>();

        public bool IsPersistance => true;

        private Harmony harmony;

        private Dictionary<int, MethodInfo> _rpcMethods = new Dictionary<int, MethodInfo>();
        private HashSet<MethodInfo> _patchedMethods = new HashSet<MethodInfo>();

        internal RPCMapper()
        {
            harmony = new Harmony("RPC Hooks");

            EventBus.Subscribe<StartRootEvent>(MapRPCs);
            EventBus.Subscribe<InvokeRPCEvent>(InvokeRPC);
        }

        internal void MapRPCs(in StartRootEvent startRootEvent)
        {
            foreach (MethodInfo method in GetAllMethods(startRootEvent.rootType))
            {
                RPCAttribute attribute = method.GetCustomAttribute<RPCAttribute>();

                if (attribute == null || method.ReturnType != typeof(void) || method.GetParameters().Length != 0)
                    continue;

                _rpcMethods[attribute.id] = method;

                if (!_patchedMethods.Add(method))
                    continue;

                NetBananaConsole.Log($"Mapping RPC {attribute.id}: {method.Name} in {method.DeclaringType.Name}");

                string postfixName = method.IsStatic
                    ? nameof(RPCUtility.PostSyncStaticMethod)
                    : nameof(RPCUtility.PostSyncInstanceMethod);

                HarmonyMethod postfix = new HarmonyMethod(AccessTools.Method(typeof(RPCUtility), postfixName));

                harmony.Patch(method, postfix: postfix);
            }
        }

        private void InvokeRPC(in InvokeRPCEvent invokeRPCEvent)
        {
            if (!_rpcMethods.TryGetValue(invokeRPCEvent.rpcId, out MethodInfo method))
            {
                NetBananaConsole.Error($"RPC: no method registered for id {invokeRPCEvent.rpcId}");
                return;
            }

            object instance = null;

            if (!method.IsStatic)
            {
                instance = SnapshotTaker.ResolveInstancePath(invokeRPCEvent.path);

                if (instance == null)
                {
                    NetBananaConsole.Error($"RPC: could not resolve instance for id {invokeRPCEvent.rpcId}");
                    return;
                }
            }

            RPCUtility.SuppressSend = true;

            try
            {
                method.Invoke(instance, null);
            }
            finally
            {
                RPCUtility.SuppressSend = false;
            }
        }

        private static List<MethodInfo> GetAllMethods(Type type)
        {
            List<MethodInfo> methods = new List<MethodInfo>();

            Type current = type;
            while (current != null && current != typeof(object))
            {
                MethodInfo[] declared = current.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                                                          BindingFlags.Instance | BindingFlags.Static |
                                                          BindingFlags.DeclaredOnly);

                for (int i = 0; i < declared.Length; i++)
                {
                    methods.Add(declared[i]);
                }

                current = current.BaseType;
            }

            return methods;
        }
    }
}

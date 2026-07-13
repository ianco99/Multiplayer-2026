using HarmonyLib;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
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
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public bool IsPersistance => true;

        private Harmony harmony;

        private Dictionary<int, MethodInfo> _rpcMethods = new Dictionary<int, MethodInfo>();
        private Dictionary<int, ParameterInfo[]> _rpcParameters = new Dictionary<int, ParameterInfo[]>();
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

                if (attribute == null)
                    continue;

                if (method.ReturnType != typeof(void))
                {
                    NetBananaConsole.Error($"RPC: {method.DeclaringType.Name}.{method.Name} must return void");
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();

                if (!AreParametersSupported(method, parameters))
                    continue;

                if (_rpcMethods.TryGetValue(attribute.id, out MethodInfo mappedMethod) && mappedMethod != method)
                {
                    NetBananaConsole.Error($"RPC: id {attribute.id} is already mapped to {mappedMethod.DeclaringType.Name}.{mappedMethod.Name}, ignoring {method.DeclaringType.Name}.{method.Name}");
                    continue;
                }

                _rpcMethods[attribute.id] = method;
                _rpcParameters[attribute.id] = parameters;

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

        private static bool AreParametersSupported(MethodInfo method, ParameterInfo[] parameters)
        {
            for (int i = 0; i < parameters.Length; i++)
            {
                Type parameterType = parameters[i].ParameterType;

                if (parameterType.IsByRef)
                {
                    NetBananaConsole.Error($"RPC: {method.DeclaringType.Name}.{method.Name} parameter '{parameters[i].Name}' is passed by reference, which is not supported");
                    return false;
                }

                if (!RPCArgumentSerializer.IsSupported(parameterType))
                {
                    NetBananaConsole.Error($"RPC: {method.DeclaringType.Name}.{method.Name} parameter '{parameters[i].Name}' of type {parameterType.Name} cannot be serialized");
                    return false;
                }
            }

            return true;
        }

        private void InvokeRPC(in InvokeRPCEvent invokeRPCEvent)
        {
            if (!_rpcMethods.TryGetValue(invokeRPCEvent.rpcId, out MethodInfo method))
            {
                NetBananaConsole.Error($"RPC: no method registered for id {invokeRPCEvent.rpcId}");
                return;
            }

            object instance = null;
            int ownerId = -1;

            if (!method.IsStatic)
            {
                instance = SnapshotTaker.ResolveInstancePath(invokeRPCEvent.path);

                if (instance == null)
                {
                    NetBananaConsole.Error($"RPC: could not resolve instance for id {invokeRPCEvent.rpcId}");
                    return;
                }

                ownerId = SnapshotTaker.GetRootOwner(invokeRPCEvent.path[0]);
            }

            int sourceClientId = NetworkService.CurrentlyHandlingPacket.clientId;

            if (!NetworkService.CanApplySync(ownerId, sourceClientId))
            {
                NetBananaConsole.Error($"RPC: rejected invoke {invokeRPCEvent.rpcId} from unauthorized source");
                return;
            }

            _rpcParameters.TryGetValue(invokeRPCEvent.rpcId, out ParameterInfo[] parameters);

            if (!RPCArgumentSerializer.TryDeserialize(invokeRPCEvent.args, parameters, out object[] arguments))
            {
                NetBananaConsole.Error($"RPC: could not decode arguments for id {invokeRPCEvent.rpcId}");
                return;
            }

            RPCUtility.SuppressSend = true;

            try
            {
                method.Invoke(instance, arguments);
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

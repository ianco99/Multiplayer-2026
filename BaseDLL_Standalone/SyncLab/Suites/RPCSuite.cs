using System;
using System.Collections.Generic;
using System.Reflection;
using ianco99.ToolBox.Services;
using NetBanana.Packets;
using NetBanana.RPC;
using NetBanana.Sync;
using SyncLab.Models;

namespace SyncLab.Suites
{
    public sealed class RPCSuite : ISyncLabSuite
    {
        private const uint ROOT_ID = 1000;
        private const int AUTHOR_CLIENT_ID = 7;
        private const int ARGUMENT_NUMBER = 42;
        private const string ARGUMENT_TEXT = "hello";
        private const float SIMPLE_CALL_SECONDS = 1f;
        private const float AFTER_EXPIRY_SECONDS = 2f;
        private const int FIRST_ARGUMENT = 0;
        private const int SECOND_ARGUMENT = 1;
        private const int MARKER = 2;

        private NetMethodsCache NetMethodsCache => ServiceProvider.Instance.GetService<NetMethodsCache>();

        private static readonly Type[] baseCallParameterTypes = new Type[] { typeof(int), typeof(string) };

        public string Name => "rpc";

        public void Run(SyncLabReport report)
        {
            CheckLookups(report);
            CheckValidation(report);
            CheckAssembly(report);
        }

        private void CheckLookups(SyncLabReport report)
        {
            MethodInfo baseMethod = typeof(RPCShapeBase).GetMethod(nameof(RPCShapeBase.BaseCall));
            bool isFoundByID = NetMethodsCache.TryGetRPC(typeof(RPCShapeRoot), RPCShapeBase.BASE_CALL_ID, out RPCData rpcByID);
            bool isFoundByMethod = NetMethodsCache.TryGetRPC(typeof(RPCShapeRoot), baseMethod, out RPCData rpcByMethod);
            report.Check(Name, "base-class RPC found by id and by method", isFoundByID && isFoundByMethod && ReferenceEquals(rpcByID, rpcByMethod), "lookups disagree");

            report.Check(Name, "root and base-class RPCs are all found", NetMethodsCache.GetRPCs(typeof(RPCShapeRoot)).Count == 3,
                $"{NetMethodsCache.GetRPCs(typeof(RPCShapeRoot)).Count} RPCs found");

            bool isDefaultFound = NetMethodsCache.TryGetRPC(typeof(RPCShapeRoot), RPCShapeRoot.DEFAULT_FLAGS_CALL_ID, out RPCData defaultFlagsRPC);
            report.Check(Name, "an [RPC] with no flags is ImportantSortable", isDefaultFound && defaultFlagsRPC.Tier == DeliveryTier.ImportantSortable, "wrong default tier");

            bool isNoArgumentsFound = NetMethodsCache.TryGetRPC(typeof(RPCShapeRoot), RPCShapeRoot.NO_ARGUMENTS_CALL_ID, out RPCData noArgumentsRPC);
            report.Check(Name, "declared flags are kept (Sortable + Encrypted)", isNoArgumentsFound && noArgumentsRPC.Tier == DeliveryTier.Sortable &&
                (noArgumentsRPC.Metadata & PacketMetadata.Encrypted) != 0, "flags changed");
        }

        private void CheckValidation(SyncLabReport report)
        {
            report.Check(Name, "List<int> parameter throws", Throws<UnsupportedRPCSignatureException>(typeof(RPCListParameterShape)), "no exception");
            report.Check(Name, "struct parameter throws", Throws<UnsupportedRPCSignatureException>(typeof(RPCStructParameterShape)), "no exception");
            report.Check(Name, "enum parameter throws", Throws<UnsupportedRPCSignatureException>(typeof(RPCEnumParameterShape)), "no exception");
            report.Check(Name, "duplicate [RPC] id across base and derived throws", Throws<DuplicateRPCIDException>(typeof(RPCDuplicateShape)), "no exception");
            report.Check(Name, "RPC without NoInlining throws", Throws<RPCMethodInlinableException>(typeof(RPCInlinableShape)), "no exception");
        }

        private void CheckAssembly(SyncLabReport report)
        {
            report.Check(Name, "call completes once with the marker first", CompletesOnce(new int[] { MARKER, FIRST_ARGUMENT, SECOND_ARGUMENT }), "wrong completion");
            report.Check(Name, "call completes once with the marker in the middle", CompletesOnce(new int[] { FIRST_ARGUMENT, MARKER, SECOND_ARGUMENT }), "wrong completion");
            report.Check(Name, "call completes once with the marker last", CompletesOnce(new int[] { FIRST_ARGUMENT, SECOND_ARGUMENT, MARKER }), "wrong completion");
            report.Check(Name, "a duplicated argument is counted once", CompletesOnce(new int[] { FIRST_ARGUMENT, FIRST_ARGUMENT, MARKER, SECOND_ARGUMENT }), "wrong completion");
            report.Check(Name, "a call without arguments completes with its marker", CompletesWithoutArguments(), "not completed");
            report.Check(Name, "an incomplete Simple call expires, an Important one does not", ExpiresOnlySimple(), "wrong expiry");
            report.Check(Name, "an argument of the wrong type is rejected", RejectsWrongType(), "accepted");
        }

        private bool Throws<ExceptionType>(Type rootType) where ExceptionType : Exception
        {
            try
            {
                NetMethodsCache.GetRPCs(rootType);
            }
            catch (ExceptionType)
            {
                return true;
            }

            return false;
        }

        private bool CompletesOnce(int[] messageOrder)
        {
            RPCInvocationAssembler assembler = new RPCInvocationAssembler();
            List<ReplicationMessage> messages = BuildCall(0, new object[] { ARGUMENT_NUMBER, ARGUMENT_TEXT }, PacketMetadata.Important);
            int completedCount = 0;
            RPCInvocationAssembler.PendingCall completedCall = null;

            for (int i = 0; i < messageOrder.Length; i++)
            {
                if (!assembler.TryAdd(messages[messageOrder[i]], 0f, out RPCInvocationAssembler.PendingCall call))
                    continue;

                completedCount++;
                completedCall = call;
            }

            if (completedCount != 1)
                return false;

            return assembler.TryBuildArguments(completedCall, baseCallParameterTypes, out object[] arguments) &&
                (int)arguments[0] == ARGUMENT_NUMBER && arguments[1] as string == ARGUMENT_TEXT;
        }

        private bool CompletesWithoutArguments()
        {
            RPCInvocationAssembler assembler = new RPCInvocationAssembler();
            List<ReplicationMessage> messages = BuildCall(0, new object[0], PacketMetadata.Sortable);

            if (!assembler.TryAdd(messages[0], 0f, out RPCInvocationAssembler.PendingCall call))
                return false;

            return assembler.TryBuildArguments(call, Type.EmptyTypes, out object[] arguments) && arguments.Length == 0;
        }

        private bool ExpiresOnlySimple()
        {
            RPCInvocationAssembler assembler = new RPCInvocationAssembler();
            List<ReplicationMessage> simpleCall = BuildCall(0, new object[] { ARGUMENT_NUMBER, ARGUMENT_TEXT }, PacketMetadata.Simple);
            List<ReplicationMessage> importantCall = BuildCall(1, new object[] { ARGUMENT_NUMBER, ARGUMENT_TEXT }, PacketMetadata.Important);

            assembler.TryAdd(simpleCall[FIRST_ARGUMENT], 0f, out RPCInvocationAssembler.PendingCall _);
            assembler.TryAdd(importantCall[FIRST_ARGUMENT], 0f, out RPCInvocationAssembler.PendingCall _);
            assembler.Expire(AFTER_EXPIRY_SECONDS, SIMPLE_CALL_SECONDS);

            assembler.TryAdd(simpleCall[SECOND_ARGUMENT], AFTER_EXPIRY_SECONDS, out RPCInvocationAssembler.PendingCall _);
            bool isSimpleCompleted = assembler.TryAdd(simpleCall[MARKER], AFTER_EXPIRY_SECONDS, out RPCInvocationAssembler.PendingCall _);
            assembler.TryAdd(importantCall[SECOND_ARGUMENT], AFTER_EXPIRY_SECONDS, out RPCInvocationAssembler.PendingCall _);
            bool isImportantCompleted = assembler.TryAdd(importantCall[MARKER], AFTER_EXPIRY_SECONDS, out RPCInvocationAssembler.PendingCall _);

            return !isSimpleCompleted && isImportantCompleted;
        }

        private bool RejectsWrongType()
        {
            RPCInvocationAssembler assembler = new RPCInvocationAssembler();
            List<ReplicationMessage> messages = BuildCall(0, new object[] { ARGUMENT_TEXT, ARGUMENT_TEXT }, PacketMetadata.Important);
            RPCInvocationAssembler.PendingCall completedCall = null;

            for (int i = 0; i < messages.Count; i++)
            {
                assembler.TryAdd(messages[i], 0f, out completedCall);
            }

            return completedCall != null && !assembler.TryBuildArguments(completedCall, baseCallParameterTypes, out object[] _);
        }

        private List<ReplicationMessage> BuildCall(uint callID, object[] arguments, PacketMetadata metadata)
        {
            List<ReplicationMessage> messages = new List<ReplicationMessage>();

            for (int i = 0; i < arguments.Length; i++)
            {
                uint[] argumentPath = new uint[] { ROOT_ID, SyncPath.RPC_SEGMENT, RPCShapeBase.BASE_CALL_ID, callID, (uint)i };
                messages.Add(new ReplicationMessage(argumentPath, arguments[i], metadata, AUTHOR_CLIENT_ID, 0, -1));
            }

            uint[] markerPath = new uint[] { ROOT_ID, SyncPath.RPC_SEGMENT, RPCShapeBase.BASE_CALL_ID, callID };
            messages.Add(new ReplicationMessage(markerPath, arguments.Length, metadata, AUTHOR_CLIENT_ID, 0, -1));
            return messages;
        }
    }
}

using ianco99.ToolBox.Blueprints;
using NetBanana;
using NetBanana.Transport;

namespace Shooter.Architecture.Data
{
    public struct ClientConfigData
    {
        [BlueprintParameter("Authority")] public NetworkAuthorityMode authority;
        [BlueprintParameter("Matchmaker Address")] public string matchmakerAddress;
        [BlueprintParameter("Matchmaker Port")] public int matchmakerPort;
        [BlueprintParameter("Matchmaker Transport")] public TransportKind matchmakerTransport;
        [BlueprintParameter("Game Transport")] public TransportKind gameTransport;
        [BlueprintParameter("Player Name")] public string playerName;
    }
}

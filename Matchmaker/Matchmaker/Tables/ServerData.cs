using ianco99.ToolBox.Blueprints;
using NetBanana;
using NetBanana.Transport;

namespace Matchmaker.Tables
{
    internal struct ServerData
    {
        [BlueprintParameter("Authority")] public NetworkAuthorityMode authority;
        [BlueprintParameter("Transport")] public TransportKind transport;
        [BlueprintParameter("Executable")] public string executable;
        [BlueprintParameter("Extra Arguments")] public string extraArguments;
        [BlueprintParameter("Show Window")] public bool isWindowShown;
    }
}

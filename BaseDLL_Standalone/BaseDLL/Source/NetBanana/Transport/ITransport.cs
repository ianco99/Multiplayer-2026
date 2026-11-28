using System.Collections.Generic;

namespace NetBanana.Transport
{
    public interface ITransport
    {
        TransportKind Kind { get; }
        bool RequiresIntegrityCheck { get; }
        void StartServer(int port);
        void Connect(string address, int port);
        void Send(int connectionID, byte[] data);
        void Disconnect(int connectionID);
        void Poll(List<TransportEvent> receivedEvents);
        void Close();
    }
}

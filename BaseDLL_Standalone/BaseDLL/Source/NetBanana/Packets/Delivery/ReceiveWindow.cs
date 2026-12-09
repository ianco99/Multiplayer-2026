using System.Collections.Generic;

namespace NetBanana.Packets.Delivery
{
    internal sealed class ReceiveWindow
    {
        private readonly HashSet<uint> receivedAheadIDs;
        private uint nextExpectedID;

        public uint NextExpectedID => nextExpectedID;

        public ReceiveWindow()
        {
            receivedAheadIDs = new HashSet<uint>();
            nextExpectedID = 0;
        }

        public bool TryAccept(uint packetID)
        {
            if (packetID < nextExpectedID)
                return false;

            if (packetID != nextExpectedID)
                return receivedAheadIDs.Add(packetID);

            nextExpectedID++;

            while (receivedAheadIDs.Remove(nextExpectedID))
            {
                nextExpectedID++;
            }

            return true;
        }
    }
}

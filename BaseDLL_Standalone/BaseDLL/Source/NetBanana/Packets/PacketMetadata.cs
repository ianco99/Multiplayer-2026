using System;

namespace NetBanana.Packets
{
    [Flags]
    public enum PacketMetadata
    {
        None = 0,
        Simple = 1,
        Discardable = Simple,
        Sortable = 2,
        Important = 4,
        Critical = 8,
        Acknowledge = 16,
        Encrypted = 32,
        ImportantSortable = Important | Sortable,
    }
}

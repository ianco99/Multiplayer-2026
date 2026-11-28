using System;
using NetBanana.Packets;

namespace SyncLab.Suites
{
    public sealed class PacketFormatSuite : ISyncLabSuite
    {
        private const int BITS_PER_BYTE = 8;

        public string Name => "packet-format";

        public void Run(SyncLabReport report)
        {
            CheckRoundTrip(report, true);
            CheckRoundTrip(report, false);
            CheckSingleBitFlips(report);
            CheckTruncations(report);
            CheckTierResolution(report);
        }

        private void CheckRoundTrip(SyncLabReport report, bool includeChecksum)
        {
            byte[] payload = new byte[] { 1, 2, 3, 250, 251, 252 };
            NetworkPacket original = new NetworkPacket(true, PacketType.ReplicateFloat, PacketMetadata.ImportantSortable | PacketMetadata.Encrypted, 123456u, -1, payload);
            byte[] data = original.Serialize(includeChecksum);
            bool isParsed = NetworkPacket.TryDeserialize(data, includeChecksum, out NetworkPacket parsed);

            bool isEqual = isParsed && parsed.IsEncrypted == original.IsEncrypted && parsed.PacketType == original.PacketType &&
                parsed.Metadata == original.Metadata && parsed.PacketID == original.PacketID && parsed.ClientID == original.ClientID &&
                parsed.Payload.Length == payload.Length;

            for (int i = 0; isEqual && i < payload.Length; i++)
            {
                isEqual = parsed.Payload[i] == payload[i];
            }

            report.Check(Name, $"round trip (checksum {includeChecksum})", isEqual, "fields differ after round trip");
            report.Check(Name, $"isEncrypted byte first (checksum {includeChecksum})", data[0] == 1, $"first byte is {data[0]}");
        }

        private void CheckSingleBitFlips(SyncLabReport report)
        {
            byte[] payload = BitConverter.GetBytes(42);
            NetworkPacket packet = new NetworkPacket(false, PacketType.ReplicateInt, PacketMetadata.Important, 7u, 3, payload);
            byte[] data = packet.Serialize(true);
            int flips = 0;
            int accepted = 0;

            for (int byteIndex = 0; byteIndex < data.Length; byteIndex++)
            {
                for (int bit = 0; bit < BITS_PER_BYTE; bit++)
                {
                    byte[] corrupted = (byte[])data.Clone();
                    corrupted[byteIndex] ^= (byte)(1 << bit);
                    flips++;

                    if (NetworkPacket.TryDeserialize(corrupted, true, out NetworkPacket ignored))
                        accepted++;
                }
            }

            report.Check(Name, $"single-bit flips rejected ({flips} flips)", accepted == 0, $"{accepted} corrupted packets accepted");
        }

        private void CheckTruncations(SyncLabReport report)
        {
            NetworkPacket packet = new NetworkPacket(false, PacketType.ReplicateString, PacketMetadata.Simple, 1u, 0, new byte[] { 9, 9, 9, 9 });
            byte[] data = packet.Serialize(true);
            int accepted = 0;

            for (int length = 0; length < data.Length; length++)
            {
                byte[] truncated = new byte[length];
                Buffer.BlockCopy(data, 0, truncated, 0, length);

                if (NetworkPacket.TryDeserialize(truncated, true, out NetworkPacket ignored))
                    accepted++;
            }

            report.Check(Name, "truncated packets rejected", accepted == 0, $"{accepted} truncated packets accepted");
        }

        private void CheckTierResolution(SyncLabReport report)
        {
            bool isImportantOverSimple = NetworkPacket.ResolveTier(PacketMetadata.Simple | PacketMetadata.Important) == DeliveryTier.Important;
            bool isCriticalStrongest = NetworkPacket.ResolveTier(PacketMetadata.Critical | PacketMetadata.Simple | PacketMetadata.Sortable) == DeliveryTier.Critical;
            bool isImportantSortable = NetworkPacket.ResolveTier(PacketMetadata.Important | PacketMetadata.Sortable | PacketMetadata.Encrypted) == DeliveryTier.ImportantSortable;
            bool isSortable = NetworkPacket.ResolveTier(PacketMetadata.Sortable | PacketMetadata.Simple) == DeliveryTier.Sortable;

            report.Check(Name, "Important wins over Simple", isImportantOverSimple, "Simple+Important did not resolve to Important");
            report.Check(Name, "Critical is the strongest tier", isCriticalStrongest, "Critical lost against weaker flags");
            report.Check(Name, "Important+Sortable resolves", isImportantSortable, "Important+Sortable+Encrypted wrong tier");
            report.Check(Name, "Sortable over Simple", isSortable, "Sortable+Simple wrong tier");
        }
    }
}

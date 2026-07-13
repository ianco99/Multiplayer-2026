using ianco99.ToolBox.Pool;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Security;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace NetBanana.Packets
{
	public readonly struct PacketType : IEquatable<PacketType>
	{
		public readonly int Value;

		public PacketType(int value)
		{
			Value = value;
		}

		//Architectural
		public static readonly PacketType CorruptedMessage = new PacketType(-1);
		public static readonly PacketType HandshakeClient = new PacketType(0);
		public static readonly PacketType HandshakeServer = new PacketType(1);
		public static readonly PacketType AddClient = new PacketType(10);
		public static readonly PacketType ConsoleLog = new PacketType(30);
		public static readonly PacketType Ping = new PacketType(40);
		public static readonly PacketType Pong = new PacketType(41);
		public static readonly PacketType DisconnectNotify = new PacketType(50);
		public static readonly PacketType DisconnectTimeout = new PacketType(51);
		public static readonly PacketType MatchWinner = new PacketType(52);


		//Matchmaker
		public static readonly PacketType MatchRequest = new PacketType(60);
		public static readonly PacketType MatchFound = new PacketType(61);
		public static readonly PacketType MatchRequestRejected = new PacketType(62);
		public static readonly PacketType ServerRedirect = new PacketType(70);


		//Test
		public static readonly PacketType GameplayTest = new PacketType(80);


		//Gameplay
		public static readonly PacketType GameStart = new PacketType(110);
		public static readonly PacketType SpawnRequest = new PacketType(120);
		public static readonly PacketType SpawnApproval = new PacketType(121);
		public static readonly PacketType DespawnRequest = new PacketType(122);
		public static readonly PacketType Despawn = new PacketType(123);
		public static readonly PacketType CommandRequest = new PacketType(124);
		public static readonly PacketType CommandRejected = new PacketType(125);

		//ServAuthGameplay
		public static readonly PacketType MouseGridInput = new PacketType(150);


		//Replication
		public static readonly PacketType ReplicateField = new PacketType(200);
		public static readonly PacketType ReplicateSByte = new PacketType(201);
		public static readonly PacketType ReplicateByte = new PacketType(202);
		public static readonly PacketType ReplicateShort = new PacketType(203);
		public static readonly PacketType ReplicateUShort = new PacketType(204);
		public static readonly PacketType ReplicateInt = new PacketType(205);
		public static readonly PacketType ReplicateUInt = new PacketType(206);
		public static readonly PacketType ReplicateLong = new PacketType(207);
		public static readonly PacketType ReplicateULong = new PacketType(208);
		public static readonly PacketType ReplicateFloat = new PacketType(209);
		public static readonly PacketType ReplicateDouble = new PacketType(210);
		public static readonly PacketType ReplicateDecimal = new PacketType(211);
		public static readonly PacketType ReplicateBool = new PacketType(212);
		public static readonly PacketType ReplicateChar = new PacketType(213);
		public static readonly PacketType ReplicateString = new PacketType(214);
		public static readonly PacketType ReplicateEnd = new PacketType(215);


		//RPC
		public static readonly PacketType RPCInvoke = new PacketType(216);

		//Chat
		public static readonly PacketType Chat = new PacketType(217);

		public bool Equals(PacketType other) => Value == other.Value;
		public override bool Equals(object obj) => obj is PacketType o && Equals(o);
		public override int GetHashCode() => Value;
		public override string ToString() => Value.ToString();

		public static bool operator ==(PacketType a, PacketType b) => a.Value == b.Value;
		public static bool operator !=(PacketType a, PacketType b) => a.Value != b.Value;
	}

	[Flags]
	public enum PacketMetadata
	{
		Simple = 1,
		Sortable = 2,
		Important = 4,
		Critical = 8,
		Acknowledge = 16,
		Encrypted = 32,
		CriticalEncrypted = 40,


		ImportantSortable = 6,
		AcknowledgeImportant = 20,
		AcknowledgeImportantSortable = 22,
		AcknowledgeCritical = 24,
	}

	enum ChecksumOperations
	{
		ShiftL = 0,
		ShiftR = 1,
		And = 2,
		Or = 3,
		Not = 4,
	}

	public struct NetworkPacket : IResettable
	{
		NetworkRandomRegistry NetworkRandomRegistry => ServiceProvider.Instance.GetService<NetworkRandomRegistry>();

		public const int CHECKSUM_SIZE = 8;

		public PacketType packetType; //LO ASIGNO YO
		public PacketMetadata packetMetadata;
		public uint packetId; //
		public int clientId; //LO ASIGNO YO
		public byte[] payload; //LO ASIGNO YO
		public int checksum1; //
		public int checksum2; //

		public NetworkPacket(PacketType packetType, PacketMetadata packetMetadata, uint packetId, int clientId,
			byte[] payload, int checksum1, int checksum2)
		{
			this.packetType = packetType;
			this.packetMetadata = packetMetadata;
			this.packetId = packetId;
			this.clientId = clientId;
			this.payload = payload;
			this.checksum1 = checksum1;
			this.checksum2 = checksum2;
		}

		public byte[] SerializePacket()
		{
			List<byte> outData = new List<byte>();

			outData.AddRange(BitConverter.GetBytes(packetType.Value));
			outData.AddRange(BitConverter.GetBytes((int)packetMetadata));
			outData.AddRange(BitConverter.GetBytes(packetId));
			outData.AddRange(BitConverter.GetBytes(clientId));

			if (packetMetadata.HasFlag(PacketMetadata.Encrypted))
			{
                NetBananaConsole.Error("original length: " + payload.Length);

				for (int i = 0; i < payload.Length; i++)
				{
                    NetBananaConsole.Error("ORIGINAL: " + payload[i]);
				}

				byte[] sasa = NetworkRandomRegistry.EncryptPayload(this);
                NetBananaConsole.Error("Encrypted length: " + sasa.Length);
				for (int i = 0; i < payload.Length; i++)
				{
                    NetBananaConsole.Error("ENCRYPTED: " + sasa[i]);
				}

				outData.AddRange(sasa);
			}
			else
				outData.AddRange(payload);


			checksum1 = ProcessChecksum(outData.ToArray());

			outData.AddRange(BitConverter.GetBytes(checksum1));

			checksum2 = ProcessChecksum(outData.ToArray());

			outData.AddRange(BitConverter.GetBytes(checksum2));
			return outData.ToArray();
		}

		public byte[] SerializePacket(byte[] payload, int secretSeed, int randomSeed)
		{
			List<byte> outData = new List<byte>();

			outData.AddRange(BitConverter.GetBytes(packetType.Value));
			outData.AddRange(BitConverter.GetBytes((int)packetMetadata));
			outData.AddRange(BitConverter.GetBytes(packetId));
			outData.AddRange(BitConverter.GetBytes(clientId));

			if (packetMetadata.HasFlag(PacketMetadata.Encrypted))
			{
				byte[] sasa = NetworkRandomRegistry.EncryptPayload(this);
				outData.AddRange(sasa);
                NetBananaConsole.Error(sasa.ToString());
			}
			else
				outData.AddRange(payload);

			checksum1 = ProcessChecksum(outData.ToArray());

			outData.AddRange(BitConverter.GetBytes(checksum1));

			checksum2 = ProcessChecksum(outData.ToArray());

			outData.AddRange(BitConverter.GetBytes(checksum2));
			return outData.ToArray();
		}

		public static NetworkPacket DeserializePacket(byte[] packet)
		{
			if (packet == null || packet.Length < CHECKSUM_SIZE)
			{
				return new NetworkPacket { packetType = PacketType.CorruptedMessage };
			}

			int payloadEnd = packet.Length - CHECKSUM_SIZE;
			int checkSum1 = BitConverter.ToInt32(packet, payloadEnd);
			int checkSum2 = BitConverter.ToInt32(packet, payloadEnd + sizeof(int));

			byte[] checkSum1Data = new byte[payloadEnd];
			Array.Copy(packet, 0, checkSum1Data, 0, payloadEnd);
			if (ProcessChecksum(checkSum1Data) != checkSum1)
			{
				NetBananaConsole.Error("Packet Checksum 1 Verification Failed.");
				return new NetworkPacket { packetType = PacketType.CorruptedMessage };
			}

			byte[] checkSum2Data = new byte[packet.Length - sizeof(int)];
			Array.Copy(packet, 0, checkSum2Data, 0, packet.Length - sizeof(int));
			if (ProcessChecksum(checkSum2Data) != checkSum2)
			{
				NetBananaConsole.Error("Packet Checksum 2 Verification Failed.");
				return new NetworkPacket { packetType = PacketType.CorruptedMessage };
			}

			int index = 0;

			try
			{
				PacketType packetType = new PacketType(BitConverter.ToInt32(packet, index));
				index += sizeof(int);

				PacketMetadata packetMetadata = (PacketMetadata)BitConverter.ToInt32(packet, index);
				index += sizeof(int);

				uint packetId = BitConverter.ToUInt32(packet, index); //Packet ID
				index += sizeof(uint);
				int clientId = BitConverter.ToInt32(packet, index); //Client ID
				index += sizeof(int);

				int payloadStart = index;

				List<byte> payload = new List<byte>();

				for (int i = payloadStart; i < payloadEnd; i++)
				{
					payload.Add(packet[i]);
				}

				return new NetworkPacket(packetType, packetMetadata, packetId, clientId, //timeStamp,
					payload.ToArray(),
					checkSum1, checkSum2);
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
				throw;
			}
		}

		public static byte[] EncryptPayload(byte[] payload, int secretSeed, int randomSeed)
		{
			//NetworkRandomRegistry
			Aes.Create();

			byte[] parsedKey = BitConverter.GetBytes(secretSeed);
			byte[] parsedIV = BitConverter.GetBytes(randomSeed);

			return EncryptBytes(payload, parsedKey, parsedIV);
		}

		private static byte[] EncryptBytes(byte[] payload, byte[] Key, byte[] IV)
		{
			// Check arguments.
			if (payload == null || payload.Length <= 0)
				throw new ArgumentNullException("plainText");
			if (Key == null || Key.Length <= 0)
				throw new ArgumentNullException("Key");
			if (IV == null || IV.Length <= 0)
				throw new ArgumentNullException("IV");
			byte[] encrypted;

			// Create an Aes object
			// with the specified key and IV.
			using (Aes aesAlg = Aes.Create())
			{
				aesAlg.Key = Key;
				aesAlg.IV = IV;

				// Create an encryptor to perform the stream transform.
				ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

				// Create the streams used for encryption.
				using (MemoryStream msEncrypt = new MemoryStream())
				{
					using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
					{
						using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
						{
							//Write all data to the stream.
							swEncrypt.Write(payload);
						}

						encrypted = msEncrypt.ToArray();
					}
				}
			}

			// Return the encrypted bytes from the memory stream.
			return encrypted;
		}

		// 1. Changed the return type from 'string' to 'byte[]'
		public static byte[] DecryptBytes(byte[] encryptedPayload, byte[] Key, byte[] IV)
		{
			// Check arguments.
			if (encryptedPayload == null || encryptedPayload.Length <= 0)
				throw new ArgumentNullException(nameof(encryptedPayload));
			if (Key == null || Key.Length <= 0)
				throw new ArgumentNullException(nameof(Key));
			if (IV == null || IV.Length <= 0)
				throw new ArgumentNullException(nameof(IV));

			// Create an Aes object with the specified key and IV.
			using (Aes aesAlg = Aes.Create())
			{
				aesAlg.Key = Key;
				aesAlg.IV = IV;

				// Create a decryptor to perform the stream transform.
				ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

				// msDecrypt acts as the INPUT stream, holding the encrypted bytes
				using (MemoryStream msDecrypt = new MemoryStream(encryptedPayload))
				{
					using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
					{
						// 2. REMOVED StreamReader. 
						// 3. ADDED a new MemoryStream to act as the OUTPUT stream.
						using (MemoryStream msPlain = new MemoryStream())
						{
							// Pull the bytes through the decryptor and into the plain memory stream
							csDecrypt.CopyTo(msPlain);

							// 4. Return the raw bytes directly
							return msPlain.ToArray();
						}
					}
				}
			}
		}


		public static int ProcessChecksum(byte[] data)
		{
			int checksum = 0;

			int index = 0;
			byte[] checksumBytes = BitConverter.GetBytes(checksum);

			//TODO: Find a work-around for i++
			//Because it calls for arithmetic module

			for (int i = 0; i < data.Length; i++)
			{
				if (index > 3)
				{
					index = 0;
					checksumBytes[index] <<= data[i];
					checksumBytes[index] <<= data[i];
				}

				checksumBytes[index] ^= data[i];
				checksumBytes[index] <<= data[i];
				checksumBytes[index] |= data[i];

				checksumBytes[index] <<= data[i];
				checksumBytes[index] <<= data[i];
				checksumBytes[index] <<= data[i];

				checksumBytes[index] ^= data[i];

				//TODO: Find a work-around for index++
				//Because it calls for arithmetic module
				index++;
			}

			checksum = BitConverter.ToInt32(checksumBytes);

			return checksum;
		}

		public void Assign(params object[] parameters)
		{
			this.packetType = (PacketType)parameters[0];
			this.packetMetadata = (PacketMetadata)parameters[1];
			this.packetId = (uint)parameters[2];
			this.clientId = (int)parameters[3];
			this.payload = (byte[])parameters[4];
		}

		public void Reset()
		{
			this.packetType = default;
			this.packetMetadata = default;
			this.packetId = 0;
			this.clientId = 0;
			this.payload = null;
			this.checksum1 = 0;
			this.checksum2 = 0;
		}
	}
}
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using ianco99.ToolBox.Services;
using Network.Packets;

namespace Network.BaseDLL
{
	public class NetworkNumberGenerator : RandomNumberGenerator, IService
	{
		public bool IsPersistance => true;

		private long _publicKey; //iv
		private long _privateKey; //key

		private const long _increment = 12345;
		private const long _modulus = 2147483648;

		
		public void SetKeys(long privateKey, long publicKey)
		{
			_privateKey = privateKey | 1;

			_publicKey = publicKey;
		}

		public override void GetBytes(byte[] data)
		{
			if (data == null) throw new ArgumentNullException(nameof(data));

			GetBytes(data.AsSpan());
		}

		public override void GetBytes(Span<byte> data)
		{
			for (int i = 0; i < data.Length; i++)
			{
				_publicKey = (_privateKey * _publicKey + _increment) % _modulus;

				data[i] = (byte)(_publicKey >> 16);
			}
		}

		public void Decrypt(byte[] data, long key)
		{
			
		}
	}
}
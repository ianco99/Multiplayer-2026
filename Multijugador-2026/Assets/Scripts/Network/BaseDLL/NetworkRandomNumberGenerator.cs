using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using ianco99.ToolBox.Services;
using Network.Packets;

namespace Network.BaseDLL
{
	public class NetworkRandomNumberGenerator : RandomNumberGenerator
	{
		private long _currentState;

		private const long Multiplier = 1103515245; // a
		private const long Increment = 12345; // c
		private const long Modulus = 2147483648; // m (2^31)


		public NetworkRandomNumberGenerator(long seed)
		{
			_currentState = seed;
		}

		public long GetLong(byte[] data)
        {
			if (data == null) throw new ArgumentNullException(nameof(data));

			GetBytes(data.AsSpan());

			return BitConverter.ToInt64(data);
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
				// The simple equation: X_{n+1} = (a * X_n + c) % m			Linear Congruential Generator (LCG)
				_currentState = (Multiplier * _currentState + Increment) % Modulus;

				// Shift right by 16 bits to grab the "most chaotic" part of the number,
				// and cast it to a byte (0-255).
				data[i] = (byte)(_currentState >> 16);
			}
		}

		public void Decrypt(byte[] data, long key)
		{
		}
	}
}
using System;
using System.Numerics;

namespace NetBanana.Utils
{
    public static class BitConverterExtensions
    {
        public const int SIZE_OF_MATRIX4X4 = sizeof(int) * 16;
        public const int SIZE_OF_VECTOR4 = sizeof(float) * 4;
        public const int SIZE_OF_VECTOR3 = sizeof(float) * 3;
        public const int SIZE_OF_VECTOR2 = sizeof(float) * 2;
        public const int SIZE_OF_VECTOR3INT = sizeof(int) * 3;
        public const int SIZE_OF_VECTOR2INT = sizeof(int) * 2;
        public const int SIZE_OF_QUATERNION = sizeof(float) * 4;

        public static byte[] GetBytes(Vector3 vector3)
        {
            byte[] data = new byte[SIZE_OF_VECTOR3];
            Buffer.BlockCopy(BitConverter.GetBytes(vector3.X), sizeof(float) * 0, data, sizeof(float) * 0, sizeof(float));
            Buffer.BlockCopy(BitConverter.GetBytes(vector3.Y), sizeof(float) * 1, data, sizeof(float) * 1, sizeof(float));
            Buffer.BlockCopy(BitConverter.GetBytes(vector3.Z), sizeof(float) * 2, data, sizeof(float) * 2, sizeof(float));
            return data;
        }

        public static byte[] GetBytes(Quaternion quaternion)
        {
            byte[] data = new byte[SIZE_OF_VECTOR3];
            Buffer.BlockCopy(BitConverter.GetBytes(quaternion.X), sizeof(float) * 0, data, sizeof(float) * 0, sizeof(float));
            Buffer.BlockCopy(BitConverter.GetBytes(quaternion.Y), sizeof(float) * 1, data, sizeof(float) * 1, sizeof(float));
            Buffer.BlockCopy(BitConverter.GetBytes(quaternion.Z), sizeof(float) * 2, data, sizeof(float) * 2, sizeof(float));
            Buffer.BlockCopy(BitConverter.GetBytes(quaternion.W), sizeof(float) * 3, data, sizeof(float) * 3, sizeof(float));
            return data;
        }

        public static Vector3 ToVector3(byte[] value, int startIndex)
        {
            return new Vector3(BitConverter.ToSingle(value, startIndex),
                BitConverter.ToSingle(value, startIndex + sizeof(float)),
                BitConverter.ToSingle(value, startIndex + sizeof(float) * 2));
        }

        public static Quaternion ToQuaternion(byte[] value, int startIndex)
        {
            return new Quaternion(BitConverter.ToSingle(value, startIndex),
                BitConverter.ToSingle(value, startIndex + sizeof(float)),
                BitConverter.ToSingle(value, startIndex + sizeof(float) * 2),
                BitConverter.ToSingle(value, startIndex + sizeof(float) * 3));
        }
    }
}

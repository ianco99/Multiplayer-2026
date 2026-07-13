using NetBanana.Logs;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace NetBanana.Reflection
{
    internal enum RPCArgumentType : byte
    {
        SByte = 1,
        Byte = 2,
        Short = 3,
        UShort = 4,
        Int = 5,
        UInt = 6,
        Long = 7,
        ULong = 8,
        Float = 9,
        Double = 10,
        Decimal = 11,
        Bool = 12,
        Char = 13,
        String = 14,
        Struct = 15,
    }

    internal static class RPCArgumentSerializer
    {
        private const int NULL_STRING_LENGTH = -1;
        private const int DECIMAL_BIT_COUNT = 4;

        private static readonly Dictionary<Type, RPCArgumentType> _tags = new Dictionary<Type, RPCArgumentType>()
        {
            { typeof(sbyte), RPCArgumentType.SByte },
            { typeof(byte), RPCArgumentType.Byte },
            { typeof(short), RPCArgumentType.Short },
            { typeof(ushort), RPCArgumentType.UShort },
            { typeof(int), RPCArgumentType.Int },
            { typeof(uint), RPCArgumentType.UInt },
            { typeof(long), RPCArgumentType.Long },
            { typeof(ulong), RPCArgumentType.ULong },
            { typeof(float), RPCArgumentType.Float },
            { typeof(double), RPCArgumentType.Double },
            { typeof(decimal), RPCArgumentType.Decimal },
            { typeof(bool), RPCArgumentType.Bool },
            { typeof(char), RPCArgumentType.Char },
            { typeof(string), RPCArgumentType.String },
        };

        internal static bool IsSupported(Type type)
        {
            if (type == null || type.IsByRef || type.IsPointer || type.IsArray)
                return false;

            if (_tags.ContainsKey(type))
                return true;

            if (type.IsEnum)
                return true;

            if (!type.IsValueType)
                return false;

            List<FieldInfo> fields = GetSerializableFields(type);

            for (int i = 0; i < fields.Count; i++)
            {
                if (!IsSupported(fields[i].FieldType))
                    return false;
            }

            return true;
        }

        internal static byte[] Serialize(object[] arguments, ParameterInfo[] parameters)
        {
            List<byte> bytes = new List<byte>();

            int count = parameters == null ? 0 : parameters.Length;

            bytes.AddRange(BitConverter.GetBytes(count));

            for (int i = 0; i < count; i++)
            {
                object value = arguments != null && i < arguments.Length ? arguments[i] : null;
                WriteValue(bytes, parameters[i].ParameterType, value);
            }

            return bytes.ToArray();
        }

        internal static bool TryDeserialize(byte[] data, ParameterInfo[] parameters, out object[] arguments)
        {
            arguments = null;

            int expected = parameters == null ? 0 : parameters.Length;

            if (expected == 0)
                return true;

            if (data == null || data.Length < sizeof(int))
            {
                NetBananaConsole.Error("RPC: expected an argument payload but none was received");
                return false;
            }

            int offset = 0;

            int count = BitConverter.ToInt32(data, offset);
            offset += sizeof(int);

            if (count != expected)
            {
                NetBananaConsole.Error($"RPC: argument count mismatch, expected {expected} but received {count}");
                return false;
            }

            object[] decoded = new object[count];

            for (int i = 0; i < count; i++)
            {
                decoded[i] = ReadValue(data, ref offset, parameters[i].ParameterType);
            }

            arguments = decoded;
            return true;
        }

        private static void WriteValue(List<byte> bytes, Type declaredType, object value)
        {
            Type effectiveType = declaredType.IsEnum ? Enum.GetUnderlyingType(declaredType) : declaredType;

            if (value == null && effectiveType != typeof(string))
                value = Activator.CreateInstance(effectiveType);

            if (_tags.TryGetValue(effectiveType, out RPCArgumentType tag))
            {
                if (declaredType.IsEnum)
                    value = Convert.ChangeType(value, effectiveType);

                bytes.Add((byte)tag);
                WritePrimitive(bytes, tag, value);
                return;
            }

            bytes.Add((byte)RPCArgumentType.Struct);
            WriteStruct(bytes, effectiveType, value);
        }

        private static void WritePrimitive(List<byte> bytes, RPCArgumentType tag, object value)
        {
            switch (tag)
            {
                case RPCArgumentType.SByte:
                    bytes.Add((byte)(sbyte)value);
                    break;
                case RPCArgumentType.Byte:
                    bytes.Add((byte)value);
                    break;
                case RPCArgumentType.Short:
                    bytes.AddRange(BitConverter.GetBytes((short)value));
                    break;
                case RPCArgumentType.UShort:
                    bytes.AddRange(BitConverter.GetBytes((ushort)value));
                    break;
                case RPCArgumentType.Int:
                    bytes.AddRange(BitConverter.GetBytes((int)value));
                    break;
                case RPCArgumentType.UInt:
                    bytes.AddRange(BitConverter.GetBytes((uint)value));
                    break;
                case RPCArgumentType.Long:
                    bytes.AddRange(BitConverter.GetBytes((long)value));
                    break;
                case RPCArgumentType.ULong:
                    bytes.AddRange(BitConverter.GetBytes((ulong)value));
                    break;
                case RPCArgumentType.Float:
                    bytes.AddRange(BitConverter.GetBytes((float)value));
                    break;
                case RPCArgumentType.Double:
                    bytes.AddRange(BitConverter.GetBytes((double)value));
                    break;
                case RPCArgumentType.Decimal:
                    int[] bits = decimal.GetBits((decimal)value);

                    for (int i = 0; i < bits.Length; i++)
                    {
                        bytes.AddRange(BitConverter.GetBytes(bits[i]));
                    }

                    break;
                case RPCArgumentType.Bool:
                    bytes.AddRange(BitConverter.GetBytes((bool)value));
                    break;
                case RPCArgumentType.Char:
                    bytes.AddRange(BitConverter.GetBytes((char)value));
                    break;
                case RPCArgumentType.String:
                    WriteString(bytes, (string)value);
                    break;
            }
        }

        private static void WriteString(List<byte> bytes, string value)
        {
            if (value == null)
            {
                bytes.AddRange(BitConverter.GetBytes(NULL_STRING_LENGTH));
                return;
            }

            byte[] textBytes = Encoding.UTF8.GetBytes(value);

            bytes.AddRange(BitConverter.GetBytes(textBytes.Length));
            bytes.AddRange(textBytes);
        }

        private static void WriteStruct(List<byte> bytes, Type structType, object value)
        {
            object instance = value ?? Activator.CreateInstance(structType);

            List<FieldInfo> fields = GetSerializableFields(structType);

            bytes.AddRange(BitConverter.GetBytes(fields.Count));

            for (int i = 0; i < fields.Count; i++)
            {
                WriteValue(bytes, fields[i].FieldType, fields[i].GetValue(instance));
            }
        }

        private static object ReadValue(byte[] data, ref int offset, Type declaredType)
        {
            RPCArgumentType tag = (RPCArgumentType)data[offset];
            offset += sizeof(byte);

            if (tag == RPCArgumentType.Struct)
                return ReadStruct(data, ref offset, declaredType);

            object value = ReadPrimitive(data, ref offset, tag);

            if (declaredType.IsEnum)
                return Enum.ToObject(declaredType, value);

            return value;
        }

        private static object ReadPrimitive(byte[] data, ref int offset, RPCArgumentType tag)
        {
            switch (tag)
            {
                case RPCArgumentType.SByte:
                    sbyte signedByteValue = (sbyte)data[offset];
                    offset += sizeof(sbyte);
                    return signedByteValue;
                case RPCArgumentType.Byte:
                    byte byteValue = data[offset];
                    offset += sizeof(byte);
                    return byteValue;
                case RPCArgumentType.Short:
                    short shortValue = BitConverter.ToInt16(data, offset);
                    offset += sizeof(short);
                    return shortValue;
                case RPCArgumentType.UShort:
                    ushort unsignedShortValue = BitConverter.ToUInt16(data, offset);
                    offset += sizeof(ushort);
                    return unsignedShortValue;
                case RPCArgumentType.Int:
                    int intValue = BitConverter.ToInt32(data, offset);
                    offset += sizeof(int);
                    return intValue;
                case RPCArgumentType.UInt:
                    uint unsignedIntValue = BitConverter.ToUInt32(data, offset);
                    offset += sizeof(uint);
                    return unsignedIntValue;
                case RPCArgumentType.Long:
                    long longValue = BitConverter.ToInt64(data, offset);
                    offset += sizeof(long);
                    return longValue;
                case RPCArgumentType.ULong:
                    ulong unsignedLongValue = BitConverter.ToUInt64(data, offset);
                    offset += sizeof(ulong);
                    return unsignedLongValue;
                case RPCArgumentType.Float:
                    float floatValue = BitConverter.ToSingle(data, offset);
                    offset += sizeof(float);
                    return floatValue;
                case RPCArgumentType.Double:
                    double doubleValue = BitConverter.ToDouble(data, offset);
                    offset += sizeof(double);
                    return doubleValue;
                case RPCArgumentType.Decimal:
                    int[] bits = new int[DECIMAL_BIT_COUNT];

                    for (int i = 0; i < DECIMAL_BIT_COUNT; i++)
                    {
                        bits[i] = BitConverter.ToInt32(data, offset);
                        offset += sizeof(int);
                    }

                    return new decimal(bits);
                case RPCArgumentType.Bool:
                    bool boolValue = BitConverter.ToBoolean(data, offset);
                    offset += sizeof(bool);
                    return boolValue;
                case RPCArgumentType.Char:
                    char charValue = BitConverter.ToChar(data, offset);
                    offset += sizeof(char);
                    return charValue;
                case RPCArgumentType.String:
                    return ReadString(data, ref offset);
            }

            NetBananaConsole.Error($"RPC: unknown argument tag {tag}");
            return null;
        }

        private static string ReadString(byte[] data, ref int offset)
        {
            int length = BitConverter.ToInt32(data, offset);
            offset += sizeof(int);

            if (length == NULL_STRING_LENGTH)
                return null;

            string value = Encoding.UTF8.GetString(data, offset, length);
            offset += length;

            return value;
        }

        private static object ReadStruct(byte[] data, ref int offset, Type structType)
        {
            int fieldCount = BitConverter.ToInt32(data, offset);
            offset += sizeof(int);

            List<FieldInfo> fields = GetSerializableFields(structType);

            if (fieldCount != fields.Count)
            {
                NetBananaConsole.Error($"RPC: {structType.Name} has {fields.Count} fields but {fieldCount} were received");
                return Activator.CreateInstance(structType);
            }

            object instance = Activator.CreateInstance(structType);

            for (int i = 0; i < fieldCount; i++)
            {
                object fieldValue = ReadValue(data, ref offset, fields[i].FieldType);
                fields[i].SetValue(instance, fieldValue);
            }

            return instance;
        }

        private static List<FieldInfo> GetSerializableFields(Type type)
        {
            List<FieldInfo> fields = new List<FieldInfo>();

            Type current = type;

            while (current != null && current != typeof(object) && current != typeof(ValueType))
            {
                FieldInfo[] declared = current.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                         BindingFlags.Instance | BindingFlags.DeclaredOnly);

                for (int i = 0; i < declared.Length; i++)
                {
                    fields.Add(declared[i]);
                }

                current = current.BaseType;
            }

            return fields;
        }
    }
}

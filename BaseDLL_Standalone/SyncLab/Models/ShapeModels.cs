using System.Collections.Generic;
using NetBanana.Packets;
using NetBanana.Sync;

namespace SyncLab.Models
{
    public enum ShapeKind
    {
        Circle = 0,
        Square = 1,
        Triangle = 7,
    }

    public struct ShapeInnerStruct
    {
        [Net(0)] public float weight;
        [Net(1)] public string label;
    }

    public struct ShapeStruct
    {
        [Net(0)] public int number;
        [Net(1)] public ShapeInnerStruct inner;
        [Net(2)] public ShapeKind kind;
    }

    public sealed class ShapeChild
    {
        [Net(0)] public double value;
        [Net(1)] public List<int> values = new List<int>();
        [Net(2)] public ShapeStruct structValue;
    }

    public class ShapeBase
    {
        [Net(0)] private int baseSecret;
        [Net(1)] protected string baseName;

        public int BaseSecret => baseSecret;

        public void SetBase(int secret, string name)
        {
            baseSecret = secret;
            baseName = name;
        }
    }

    public sealed class ShapeRoot : ShapeBase
    {
        [Net(10)] public sbyte sbyteValue;
        [Net(11)] public byte byteValue;
        [Net(12)] public short shortValue;
        [Net(13)] public ushort ushortValue;
        [Net(14)] public int intValue;
        [Net(15)] public uint uintValue;
        [Net(16)] public long longValue;
        [Net(17)] public ulong ulongValue;
        [Net(18, PacketMetadata.Sortable)] public float floatValue;
        [Net(19)] public double doubleValue;
        [Net(20)] public decimal decimalValue;
        [Net(21)] public bool boolValue;
        [Net(22)] public char charValue;
        [Net(23, PacketMetadata.Important | PacketMetadata.Encrypted)] public string stringValue;
        [Net(24)] public string nullString;
        [Net(25)] public ShapeKind kind;
        [Net(30)] private ShapeChild child;
        [Net(31)] internal ShapeStruct structValue;
        [Net(32)] public int[] numbers = new int[0];
        [Net(33)] public int[,] grid = new int[0, 0];
        [Net(34)] public float[,,] cube = new float[0, 0, 0];
        [Net(35)] public int[][] jagged = new int[0][];
        [Net(36)] public List<ShapeStruct> structList = new List<ShapeStruct>();
        [Net(37)] public List<List<float>> nestedLists = new List<List<float>>();
        [Net(38)] public Queue<int> queue = new Queue<int>();
        [Net(39)] public Stack<string> stack = new Stack<string>();
        [Net(40)] public Dictionary<string, List<ShapeStruct>> dictionary = new Dictionary<string, List<ShapeStruct>>();
        [Net(41)] public Dictionary<ShapeKind, int> enumDictionary = new Dictionary<ShapeKind, int>();
        [Net(42)] public List<ShapeChild> children = new List<ShapeChild>();
        [Net(43)] public ShapeChild nullChild;
        [Net(44)] public Dictionary<ShapeStruct, string> structKeyDictionary = new Dictionary<ShapeStruct, string>();

        public ShapeChild Child => child;

        public void SetChild(ShapeChild child)
        {
            this.child = child;
        }
    }

    public class DuplicateBase
    {
        [Net(5)] public int first;
    }

    public sealed class DuplicateDerived : DuplicateBase
    {
        [Net(5)] public int second;
    }

    public sealed class CircularShape
    {
        [Net(0)] public CircularShape next;
    }

    public sealed class UnsupportedShape
    {
        [Net(0)] public HashSet<int> values = new HashSet<int>();
    }
}

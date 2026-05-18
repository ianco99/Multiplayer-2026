using ianco99.ToolBox.Services;
using System.Numerics;

namespace BaseDLL.Source.BaseDLL
{
    public struct SmollNetObject
    {
        public uint id;
        public int objType;
        public Vector3 position;
        public Vector3 rotationEuler;
    }

    internal class SmollNetworkFactory : IService
    {
        public uint lastId = 0;

        public bool IsPersistance => false;

        public SmollNetObject RequestSpawn(int objType, Vector3 position, Vector3 rotationEuler)
        {
            lastId++;

            return new SmollNetObject { id = lastId, objType = objType, position = position, rotationEuler = rotationEuler };
        }
    }
}

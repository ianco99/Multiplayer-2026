using ianco99.ToolBox.Events;
using System;

namespace NetBanana.Events
{
    public struct StartRootEvent : IEvent
    {
        public Type rootType;
        public object rootObject;
        public int ownerClientId;

        public void Assign(params object[] parameters)
        {
            rootType = (Type)parameters[0];
            rootObject = parameters[1];
            ownerClientId = (int)parameters[2];
        }

        public void Reset()
        {
            rootType = default(Type);
            rootObject = default(object);
            ownerClientId = default(int);
        }
    }
}

using ianco99.ToolBox.Services;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace NetBanana.Entities
{
    internal class NetworkEntityFactory : IService, IDisposable
    {
        private Dictionary<string, Type> entityClassNameToType;
        private Dictionary<string, Type> entityTypeNameToType;
        private MethodInfo registerEntityMethod;
        private MethodInfo raiseEntityCreatedMethod;

        private Dictionary<Type, object> creationSubscriptions;
        private MethodInfo subscribeToCreationMethod;
        private MethodInfo unsubscribeMethod;
        private MethodInfo raiseEntityRequestAcceptedMethod;

        private uint lastAssignedEntityId;
        
        public bool IsPersistance => false;
        
        
        public NetworkEntityFactory()
        {
            this.lastAssignedEntityId = NetworkEntity.UNASSIGNED_ENTITY_ID;
            

        }


        public void Dispose()
        {

        }
    }
}

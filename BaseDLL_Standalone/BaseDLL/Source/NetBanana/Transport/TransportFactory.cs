using System;
using System.Collections.Generic;
using System.Reflection;
using ianco99.ToolBox.Services;

namespace NetBanana.Transport
{
    internal sealed class TransportFactory : IService
    {
        public bool IsPersistance => true;

        private readonly Dictionary<TransportKind, Type> transportTypeByKind;

        public TransportFactory()
        {
            transportTypeByKind = new Dictionary<TransportKind, Type>();
            Type[] types = typeof(TransportFactory).Assembly.GetTypes();

            for (int i = 0; i < types.Length; i++)
            {
                if (types[i].IsAbstract || !typeof(ITransport).IsAssignableFrom(types[i]))
                    continue;

                TransportAttribute attribute = types[i].GetCustomAttribute<TransportAttribute>();

                if (attribute == null)
                    continue;

                if (transportTypeByKind.ContainsKey(attribute.Kind))
                    throw new DuplicateTransportException($"Transport {attribute.Kind} is declared by {transportTypeByKind[attribute.Kind].Name} and {types[i].Name}");

                transportTypeByKind.Add(attribute.Kind, types[i]);
            }
        }

        public bool Supports(TransportKind kind) => transportTypeByKind.ContainsKey(kind);

        public ITransport Create(TransportKind kind)
        {
            if (!transportTypeByKind.TryGetValue(kind, out Type transportType))
                throw new MissingTransportException($"No transport registered for {kind}");

            return (ITransport)Activator.CreateInstance(transportType);
        }
    }
}

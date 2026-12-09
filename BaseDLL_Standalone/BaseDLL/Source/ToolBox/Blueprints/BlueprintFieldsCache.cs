using System;
using System.Collections.Generic;
using System.Reflection;
using ianco99.ToolBox.Services;

namespace ianco99.ToolBox.Blueprints
{
    public sealed class BlueprintFieldsCache : IService
    {
        public bool IsPersistance => true;

        private readonly Dictionary<Type, List<(FieldInfo field, BlueprintParameterAttribute attribute)>> boundFieldsByType;

        public BlueprintFieldsCache()
        {
            boundFieldsByType = new Dictionary<Type, List<(FieldInfo field, BlueprintParameterAttribute attribute)>>();
        }

        public List<(FieldInfo field, BlueprintParameterAttribute attribute)> GetBoundFields(Type type)
        {
            if (boundFieldsByType.TryGetValue(type, out List<(FieldInfo field, BlueprintParameterAttribute attribute)> cachedFields))
                return cachedFields;

            List<(FieldInfo field, BlueprintParameterAttribute attribute)> boundFields = new List<(FieldInfo field, BlueprintParameterAttribute attribute)>();
            Type currentType = type;

            while (currentType != null && currentType != typeof(object))
            {
                FieldInfo[] declaredFields = currentType.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.DeclaredOnly);

                for (int i = 0; i < declaredFields.Length; i++)
                {
                    BlueprintParameterAttribute attribute = declaredFields[i].GetCustomAttribute<BlueprintParameterAttribute>();

                    if (attribute != null)
                        boundFields.Add((declaredFields[i], attribute));
                }

                currentType = currentType.BaseType;
            }

            boundFieldsByType.Add(type, boundFields);
            return boundFields;
        }
    }
}

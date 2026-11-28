using System;
using System.Collections.Generic;
using System.Reflection;
using ianco99.ToolBox.Cast;
using ianco99.ToolBox.Services;

namespace ianco99.ToolBox.Blueprints
{
    public sealed class BlueprintBinder : IService
    {
        public bool IsPersistance => true;

        private BlueprintRegistry BlueprintRegistry => ServiceProvider.Instance.GetService<BlueprintRegistry>();
        private BlueprintFieldsCache BlueprintFieldsCache => ServiceProvider.Instance.GetService<BlueprintFieldsCache>();

        public void Apply(ref object instance, string blueprintTable, string blueprintID)
        {
            if (!BlueprintRegistry.ContainsTable(blueprintTable))
                throw new DataMisalignedException($"Missing blueprint table {blueprintTable}");

            List<(FieldInfo field, BlueprintParameterAttribute attribute)> boundFields = BlueprintFieldsCache.GetBoundFields(instance.GetType());

            for (int i = 0; i < boundFields.Count; i++)
            {
                string header = boundFields[i].attribute.ParameterHeader;
                string rawValue = BlueprintRegistry[blueprintTable, blueprintID, header];
                object castedValue;

                try
                {
                    castedValue = StringCast.Convert(rawValue, boundFields[i].field.FieldType);
                }
                catch (InvalidCastException exception)
                {
                    throw new DataMisalignedException($"Table {blueprintTable}, id {blueprintID}, column {header}: {exception.Message}");
                }

                boundFields[i].field.SetValue(instance, castedValue);
            }
        }
    }
}

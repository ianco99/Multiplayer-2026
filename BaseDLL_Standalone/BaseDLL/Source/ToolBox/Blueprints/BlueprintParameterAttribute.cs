using System;

namespace ianco99.ToolBox.Blueprints
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class BlueprintParameterAttribute : Attribute
    {
        private readonly string parameterHeader;
        public string ParameterHeader => parameterHeader;

        public BlueprintParameterAttribute(string parameterHeader)
        {
            this.parameterHeader = parameterHeader;
        }
    }
}

using System;
using NetBanana.Reflection;

namespace Testing
{
    [Serializable]
    public class TestSyncElement
    {
        public TestSyncElement()
        {
        }

        public TestSyncElement(float value)
        {
            this.value = value;
        }

        [Net(100)] public float value;
    }
}

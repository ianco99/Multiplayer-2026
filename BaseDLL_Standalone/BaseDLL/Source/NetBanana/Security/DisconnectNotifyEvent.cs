using ianco99.ToolBox.Events;

namespace NetBanana.Security
{
    public struct DisconnectNotifyEvent : IEvent
    {
        public bool voluntarily;
        public int quitterId;

        public void Assign(params object[] parameters)
        {
            voluntarily = (bool)parameters[0];
            quitterId = (int)parameters[1];
        }

        public void Reset()
        {
            voluntarily = false;
            quitterId = 0;
        }
    }
}

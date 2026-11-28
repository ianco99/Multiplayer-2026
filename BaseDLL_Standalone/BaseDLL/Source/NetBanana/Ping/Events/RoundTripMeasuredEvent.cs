using ianco99.ToolBox.Events;

namespace NetBanana.Ping.Events
{
    public struct RoundTripMeasuredEvent : IEvent
    {
        public int clientID;
        public float roundTripSeconds;

        public void Assign(params object[] parameters)
        {
            clientID = (int)parameters[0];
            roundTripSeconds = (float)parameters[1];
        }

        public void Reset()
        {
            clientID = default(int);
            roundTripSeconds = default(float);
        }
    }
}

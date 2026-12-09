using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct MatchPhaseChangedEvent : IEvent
    {
        public int previousPhase;
        public int phase;

        public void Assign(params object[] parameters)
        {
            previousPhase = (int)parameters[0];
            phase = (int)parameters[1];
        }

        public void Reset()
        {
            previousPhase = default(int);
            phase = default(int);
        }
    }
}

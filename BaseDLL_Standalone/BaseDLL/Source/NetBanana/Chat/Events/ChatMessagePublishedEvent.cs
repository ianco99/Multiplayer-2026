using ianco99.ToolBox.Events;

namespace NetBanana.Chat.Events
{
    public struct ChatMessagePublishedEvent : IEvent
    {
        public int senderClientID;
        public string senderName;
        public string text;

        public void Assign(params object[] parameters)
        {
            senderClientID = (int)parameters[0];
            senderName = parameters[1] as string;
            text = parameters[2] as string;
        }

        public void Reset()
        {
            senderClientID = default(int);
            senderName = default(string);
            text = default(string);
        }
    }
}

using ianco99.ToolBox.Events;

namespace NetBanana.Chat.Events
{
    public struct ChatFilePublishedEvent : IEvent
    {
        public int senderClientID;
        public string senderName;
        public int transferID;
        public string fileName;

        public void Assign(params object[] parameters)
        {
            senderClientID = (int)parameters[0];
            senderName = parameters[1] as string;
            transferID = (int)parameters[2];
            fileName = parameters[3] as string;
        }

        public void Reset()
        {
            senderClientID = default(int);
            senderName = default(string);
            transferID = default(int);
            fileName = default(string);
        }
    }
}

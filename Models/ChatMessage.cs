using System;
using Newtonsoft.Json;

namespace Projekt_c4.Models
{
    public class ChatMessage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;

        [JsonIgnore]
        public bool IsSentByMe { get; set; }

        [JsonIgnore]
        public bool IsReceivedByMe => !IsSentByMe;

        [JsonIgnore]
        public string FormattedTime => Timestamp.ToString("HH:mm");
    }
}

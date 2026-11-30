using System;

namespace Projekt_c4.Models
{
    public class FriendRequest
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // "Pending", "Accepted"
    }
}
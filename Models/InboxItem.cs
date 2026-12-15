using System;
using Microsoft.Maui.Controls;

namespace Projekt_c4.Models
{
    public enum InboxItemType
    {
        FriendRequest,
        ChatMessage
    }

    public class InboxItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public InboxItemType Type { get; set; }

        public FriendRequest? FriendRequest { get; set; }
        public ChatMessage? Message { get; set; }
        public User? SenderUser { get; set; }

        public string Title => Type == InboxItemType.FriendRequest
            ? (FriendRequest?.SenderName ?? "Użytkownik")
            : (SenderUser?.FullName ?? "Użytkownik");

        public string Subtitle => Type == InboxItemType.FriendRequest
            ? "chce zostać Twoim znajomym!"
            : $"Wiadomość: \"{Message?.Text}\"";

        public ImageSource ProfileImage => SenderUser?.ProfileImageSource ?? ImageSource.FromFile("default_avatar.png");

        public bool IsFriendRequest => Type == InboxItemType.FriendRequest;
        public bool IsChatMessage => Type == InboxItemType.ChatMessage;
    }
}

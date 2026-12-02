using Microsoft.Maui.Controls;

namespace Projekt_c4.Models
{
    public class UserSearchItem : BindableObject
    {
        public User User { get; set; } = new User();

        private string _friendStatus = "None"; // "None", "Pending", "Accepted"
        public string FriendStatus
        {
            get => _friendStatus;
            set
            {
                _friendStatus = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotFriend));
                OnPropertyChanged(nameof(IsPending));
                OnPropertyChanged(nameof(IsAccepted));
                OnPropertyChanged(nameof(IsInvitedOrFriend));
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public bool IsNotFriend => FriendStatus == "None";
        public bool IsPending => FriendStatus == "Pending";
        public bool IsAccepted => FriendStatus == "Accepted";
        public bool IsInvitedOrFriend => FriendStatus == "Pending" || FriendStatus == "Accepted";

        public string StatusText => FriendStatus switch
        {
            "Pending" => "Wysłano zaproszenie",
            "Accepted" => "Już w znajomych",
            _ => string.Empty
        };
    }
}

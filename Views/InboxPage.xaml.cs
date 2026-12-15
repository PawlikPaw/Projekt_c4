using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class InboxPage : ContentPage
    {
        public InboxPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadRequests();
        }

        private async Task LoadRequests()
        {
            int myId = MainViewModel.Instance.CurrentUserId;
            if (myId == 0) return;

            var items = new List<InboxItem>();

            // 1. POBIERANIE OCZEKUJĄCYCH ZAPROSZEŃ DO ZNAJOMYCH
            var pendingRequests = await App.FirebaseCloud.GetPendingRequestsAsync(myId);
            var cloudUsers = await App.FirebaseCloud.GetAllUsersAsync();

            foreach (var req in pendingRequests)
            {
                var senderUser = cloudUsers.FirstOrDefault(u => u.Id == req.SenderId);
                items.Add(new InboxItem
                {
                    Type = InboxItemType.FriendRequest,
                    FriendRequest = req,
                    SenderUser = senderUser
                });
            }

            // 2. POBIERANIE OSTATNICH WIADOMOŚCI OD ZNAJOMYCH
            var friends = await App.FirebaseCloud.GetFriendsAsync(myId);
            foreach (var friend in friends)
            {
                var msgs = await App.FirebaseCloud.GetChatMessagesAsync(myId, friend.Id);
                var lastReceived = msgs.LastOrDefault(m => m.ReceiverId == myId);

                if (lastReceived != null)
                {
                    items.Add(new InboxItem
                    {
                        Type = InboxItemType.ChatMessage,
                        Message = lastReceived,
                        SenderUser = friend
                    });
                }
            }

            RequestsCollectionView.ItemsSource = items;
        }

        private async void OnAcceptTapped(object sender, EventArgs e)
        {
            if (sender is Image image && image.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap && tap.CommandParameter is FriendRequest req)
            {
                req.Status = "Accepted";
                await App.FirebaseCloud.UpdateFriendRequestAsync(req);
                await LoadRequests();
                await DisplayAlert("Sukces", $"Zaakceptowano zaproszenie od {req.SenderName}!", "OK");
            }
        }

        private async void OnRejectTapped(object sender, EventArgs e)
        {
            if (sender is Image image && image.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap && tap.CommandParameter is FriendRequest req)
            {
                req.Status = "Rejected";
                await App.FirebaseCloud.UpdateFriendRequestAsync(req);
                await LoadRequests();
            }
        }

        private async void OnOpenChatTapped(object sender, EventArgs e)
        {
            if (sender is Image image && image.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap && tap.CommandParameter is User friend)
            {
                await Navigation.PushModalAsync(new ChatPage(friend));
            }
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private void OnGoToLoginClicked(object sender, EventArgs e)
        {
            Shell.Current.GoToAsync("//ProfileTab");
        }
    }
}

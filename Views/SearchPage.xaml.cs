using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class SearchPage : ContentPage
    {
        private List<UserSearchItem> _allSearchItems = new List<UserSearchItem>();

        public SearchPage()
        {
            InitializeComponent();
            BindingContext = MainViewModel.Instance;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (MainViewModel.Instance.IsLoggedIn)
            {
                int myId = MainViewModel.Instance.CurrentUserId;
                var cloudUsers = await App.FirebaseCloud.GetAllUsersAsync();
                var myRequests = await App.FirebaseCloud.GetAllFriendRequestsForUserAsync(myId);

                var validUsers = cloudUsers.Where(u => u.Id != myId && !u.IsPrivate).ToList();

                _allSearchItems = validUsers.Select(u =>
                {
                    var req = myRequests.FirstOrDefault(r => (r.SenderId == myId && r.ReceiverId == u.Id) || (r.SenderId == u.Id && r.ReceiverId == myId));
                    string status = "None";
                    if (req != null)
                    {
                        if (req.Status == "Accepted") status = "Accepted";
                        else if (req.Status == "Pending") status = "Pending";
                    }

                    return new UserSearchItem
                    {
                        User = u,
                        FriendStatus = status
                    };
                }).ToList();

                FilterUsers(UserSearchBar.Text);
            }
        }

        private void OnSearchBarTextChanged(object sender, TextChangedEventArgs e)
        {
            FilterUsers(e.NewTextValue);
        }

        private void OnSearchButtonPressed(object sender, EventArgs e)
        {
            FilterUsers(UserSearchBar.Text);
        }

        private void FilterUsers(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                UsersCollectionView.ItemsSource = _allSearchItems;
            }
            else
            {
                var lowerQuery = query.ToLowerInvariant();
                var filtered = _allSearchItems.Where(item =>
                    (item.User.FirstName?.ToLowerInvariant().Contains(lowerQuery) == true) ||
                    (item.User.LastName?.ToLowerInvariant().Contains(lowerQuery) == true) ||
                    (item.User.Email?.ToLowerInvariant().Contains(lowerQuery) == true)
                ).ToList();
                UsersCollectionView.ItemsSource = filtered;
            }
        }

        private async void OnGlobalRankingClicked(object sender, EventArgs e)
        {
            await Navigation.PushModalAsync(new RankingPage(isGlobal: true));
        }

        private async void OnUserTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is User selectedUser)
            {
                await Navigation.PushModalAsync(new OtherUserProfilePage(selectedUser));
            }
        }

        private async void OnAddFriendTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is UserSearchItem item)
            {
                int myId = MainViewModel.Instance.CurrentUserId;
                if (myId == 0) return;

                var newRequest = new FriendRequest
                {
                    SenderId = myId,
                    ReceiverId = item.User.Id,
                    SenderName = MainViewModel.Instance.CurrentUserName,
                    Status = "Pending"
                };

                await App.FirebaseCloud.SendFriendRequestAsync(newRequest);

                // Od razu zmień status na "Pending" (Wysłano zaproszenie) i przełącz plusik w checkmark!
                item.FriendStatus = "Pending";
            }
        }

        private void OnGoToLoginClicked(object sender, EventArgs e)
        {
            Shell.Current.GoToAsync("//ProfileTab");
        }
    }
}

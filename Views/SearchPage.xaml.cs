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
        private List<User> _allUsers = new List<User>();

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
                // Pobierz użytkowników z Firebase oraz z lokalnej bazy (żeby działało nawet gdy FirebaseURL 404 testowo)
                var cloudUsers = await App.FirebaseCloud.GetAllUsersAsync();

                _allUsers = cloudUsers;

                // Odfiltrowujemy siebie samego ORAZ profile ustawione na prywatne
                _allUsers = _allUsers.Where(u => u.Id != MainViewModel.Instance.CurrentUserId && !u.IsPrivate).ToList();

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
                UsersCollectionView.ItemsSource = _allUsers;
            }
            else
            {
                var lowerQuery = query.ToLowerInvariant();
                var filtered = _allUsers.Where(u =>
                    (u.FirstName?.ToLowerInvariant().Contains(lowerQuery) == true) ||
                    (u.LastName?.ToLowerInvariant().Contains(lowerQuery) == true) ||
                    (u.Email?.ToLowerInvariant().Contains(lowerQuery) == true)
                ).ToList();
                UsersCollectionView.ItemsSource = filtered;
            }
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
            if (e.Parameter is User targetUser)
            {
                int myId = MainViewModel.Instance.CurrentUserId;
                if (myId == 0) return;

                var newRequest = new FriendRequest
                {
                    SenderId = myId,
                    ReceiverId = targetUser.Id,
                    SenderName = MainViewModel.Instance.CurrentUserName,
                    Status = "Pending"
                };

                await App.FirebaseCloud.SendFriendRequestAsync(newRequest);
                await DisplayAlert("Wysłano", $"Wysłano zaproszenie do znajomych do: {targetUser.FullName}", "OK");
            }
        }

        private void OnGoToLoginClicked(object sender, EventArgs e)
        {
            Shell.Current.GoToAsync("//ProfileTab");
        }
    }
}

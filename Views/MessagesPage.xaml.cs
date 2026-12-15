using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class MessagesPage : ContentPage
    {
        public MessagesPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (MainViewModel.Instance.IsLoggedIn)
            {
                var friends = await App.FirebaseCloud.GetFriendsAsync(MainViewModel.Instance.CurrentUserId);
                FriendsCollectionView.ItemsSource = friends;
            }
        }

        private async void OnOpenInboxTapped(object sender, EventArgs e)
        {
            await Navigation.PushModalAsync(new InboxPage());
        }

        private async void OnFriendChatTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is User selectedFriend)
            {
                await Navigation.PushModalAsync(new ChatPage(selectedFriend));
            }
        }

        private void OnGoToLoginClicked(object sender, EventArgs e)
        {
            Shell.Current.GoToAsync("//ProfileTab");
        }
    }
}

using System;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class FriendsPage : ContentPage
    {
        public FriendsPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (MainViewModel.Instance.CurrentUserId != 0)
            {
                var friends = await App.FirebaseCloud.GetFriendsAsync(MainViewModel.Instance.CurrentUserId);
                FriendsCollectionView.ItemsSource = friends;
            }
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private async void OnRankingClicked(object sender, EventArgs e)
        {
            await Navigation.PushModalAsync(new RankingPage());
        }

        private async void OnFriendTapped(object sender, EventArgs e)
        {
            if (sender is Image image && image.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap && tap.CommandParameter is User targetUser)
            {
                var userProfilePage = new OtherUserProfilePage(targetUser);
                await Navigation.PushModalAsync(userProfilePage);
            }
        }
    }
}
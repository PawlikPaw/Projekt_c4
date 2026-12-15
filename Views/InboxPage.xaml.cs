using System;
using System.Collections.Generic;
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
            if (MainViewModel.Instance.CurrentUserId != 0)
            {
                var requests = await App.FirebaseCloud.GetPendingRequestsAsync(MainViewModel.Instance.CurrentUserId);
                RequestsCollectionView.ItemsSource = requests;
            }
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
            if (sender is Image label && label.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap && tap.CommandParameter is FriendRequest req)
            {
                req.Status = "Rejected";
                await App.FirebaseCloud.UpdateFriendRequestAsync(req);
                await LoadRequests();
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

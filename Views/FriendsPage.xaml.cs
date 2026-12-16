using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class FriendsPage : ContentPage
    {
        private bool _isEditMode = false;
        public bool IsEditMode
        {
            get => _isEditMode;
            set
            {
                _isEditMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotEditMode));
            }
        }

        public bool IsNotEditMode => !IsEditMode;

        private bool _hasFriends = false;
        public bool HasFriends
        {
            get => _hasFriends;
            set
            {
                _hasFriends = value;
                OnPropertyChanged();
            }
        }

        private List<UserSelectionItem> _friendItems = new List<UserSelectionItem>();

        public FriendsPage()
        {
            InitializeComponent();
            BindingContext = this;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadFriendsAsync();
        }

        private async Task LoadFriendsAsync()
        {
            int myId = MainViewModel.Instance.CurrentUserId;
            if (myId != 0)
            {
                var friends = await App.FirebaseCloud.GetFriendsAsync(myId);
                _friendItems = friends.Select(f => new UserSelectionItem { User = f }).ToList();
                HasFriends = _friendItems.Count > 0;
                FriendsCollectionView.ItemsSource = _friendItems;
            }
            else
            {
                HasFriends = false;
            }
        }

        private void OnToggleEditModeClicked(object sender, EventArgs e)
        {
            IsEditMode = true;
        }

        private void OnCancelEditModeClicked(object sender, EventArgs e)
        {
            IsEditMode = false;
            foreach (var item in _friendItems)
            {
                item.IsSelected = false;
            }
        }

        private async void OnConfirmDeleteFriendsClicked(object sender, EventArgs e)
        {
            var selectedItems = _friendItems.Where(i => i.IsSelected).ToList();
            if (!selectedItems.Any())
            {
                await DisplayAlert("Uwaga", "Zaznacz przynajmniej jednego znajomego do usunięcia.", "OK");
                return;
            }

            bool confirm = await DisplayAlert("Potwierdzenie", $"Czy na pewno chcesz usunąć zaznaczonych znajomych ({selectedItems.Count})?", "Tak", "Nie");
            if (!confirm) return;

            int myId = MainViewModel.Instance.CurrentUserId;
            foreach (var item in selectedItems)
            {
                // Usuwanie relacji znajomości w chmurze (dwustronne)
                await App.FirebaseCloud.RemoveFriendshipAsync(myId, item.User.Id);
            }

            IsEditMode = false;
            await LoadFriendsAsync();
            await DisplayAlert("Sukces", "Usunięto wybranych znajomych.", "OK");
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private async void OnRankingClicked(object sender, EventArgs e)
        {
            await Navigation.PushModalAsync(new RankingPage());
        }

        private async void OnFriendTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is User targetUser)
            {
                await Navigation.PushModalAsync(new OtherUserProfilePage(targetUser));
            }
        }
    }
}

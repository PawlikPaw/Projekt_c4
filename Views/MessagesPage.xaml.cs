using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class MessagesPage : ContentPage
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

        private bool _hasChats = false;
        public bool HasChats
        {
            get => _hasChats;
            set
            {
                _hasChats = value;
                OnPropertyChanged();
            }
        }

        private List<UserSelectionItem> _chatItems = new List<UserSelectionItem>();

        public MessagesPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadFriendsAsync();
        }

        private async Task LoadFriendsAsync()
        {
            if (MainViewModel.Instance.IsLoggedIn)
            {
                var friends = await App.FirebaseCloud.GetFriendsAsync(MainViewModel.Instance.CurrentUserId);
                _chatItems = friends.Select(f => new UserSelectionItem { User = f }).ToList();
                HasChats = _chatItems.Count > 0;
                FriendsCollectionView.ItemsSource = _chatItems;
            }
            else
            {
                HasChats = false;
            }
        }

        private void OnToggleEditModeClicked(object sender, EventArgs e)
        {
            IsEditMode = true;
        }

        private void OnCancelEditModeClicked(object sender, EventArgs e)
        {
            IsEditMode = false;
            foreach (var item in _chatItems)
            {
                item.IsSelected = false;
            }
        }

        private async void OnConfirmDeleteChatsClicked(object sender, EventArgs e)
        {
            var selectedItems = _chatItems.Where(i => i.IsSelected).ToList();
            if (!selectedItems.Any())
            {
                await DisplayAlert("Uwaga", "Zaznacz przynajmniej jeden czat do usunięcia.", "OK");
                return;
            }

            bool confirm = await DisplayAlert("Potwierdzenie", $"Czy na pewno chcesz usunąć historię wiadomości z zaznaczonymi znajomymi ({selectedItems.Count})?", "Tak", "Nie");
            if (!confirm) return;

            int myId = MainViewModel.Instance.CurrentUserId;
            foreach (var item in selectedItems)
            {
                // Usuwamy historię rozmowy w chmurze
                await App.FirebaseCloud.DeleteChatRoomAsync(myId, item.User.Id);
            }

            IsEditMode = false;
            await LoadFriendsAsync();
            await DisplayAlert("Sukces", "Usunięto zaznaczone konwersacje.", "OK");
        }

        private async void OnOpenInboxTapped(object sender, EventArgs e)
        {
            await Navigation.PushModalAsync(new InboxPage());
        }

        private async void OnFriendChatTapped(object sender, TappedEventArgs e)
        {
            if (IsEditMode) return;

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

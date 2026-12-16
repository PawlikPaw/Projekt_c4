using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class ChatPage : ContentPage
    {
        private User _friend;
        private IDispatcherTimer? _chatRefreshTimer;

        public ChatPage(User friend)
        {
            InitializeComponent();
            _friend = friend;

            FriendNameLabel.Text = _friend.FullName;
            FriendAvatar.Source = _friend.ProfileImageSource;

            StartChatRefreshTimer();
        }

        private void StartChatRefreshTimer()
        {
            _chatRefreshTimer = Dispatcher.CreateTimer();
            _chatRefreshTimer.Interval = TimeSpan.FromSeconds(2);
            _chatRefreshTimer.Tick += async (s, e) => await LoadMessagesAsync();
            _chatRefreshTimer.Start();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            int myId = MainViewModel.Instance.CurrentUserId;
            if (myId > 0 && _friend != null)
            {
                Microsoft.Maui.Storage.Preferences.Default.Set($"LastReadMsg_{myId}_{_friend.Id}", DateTime.Now.Ticks);
            }
            await LoadMessagesAsync();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _chatRefreshTimer?.Stop();
        }

        private async Task LoadMessagesAsync()
        {
            int myId = MainViewModel.Instance.CurrentUserId;
            if (myId == 0 || _friend == null) return;

            var messages = await App.FirebaseCloud.GetChatMessagesAsync(myId, _friend.Id);

            foreach (var m in messages)
            {
                m.IsSentByMe = (m.SenderId == myId);
            }

            var currentList = MessagesCollectionView.ItemsSource as List<ChatMessage>;
            if (currentList == null || currentList.Count != messages.Count)
            {
                MessagesCollectionView.ItemsSource = messages;
                if (messages.Any())
                {
                    MessagesCollectionView.ScrollTo(messages.Last(), position: ScrollToPosition.End, animate: false);
                }
            }
        }

        private async void OnSendMessageClicked(object sender, EventArgs e)
        {
            string text = MessageEntry.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(text)) return;

            int myId = MainViewModel.Instance.CurrentUserId;
            if (myId == 0 || _friend == null) return;

            MessageEntry.Text = string.Empty;

            var newMessage = new ChatMessage
            {
                SenderId = myId,
                ReceiverId = _friend.Id,
                Text = text,
                Timestamp = DateTime.Now
            };

            await App.FirebaseCloud.SendChatMessageAsync(newMessage);
            await LoadMessagesAsync();
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}

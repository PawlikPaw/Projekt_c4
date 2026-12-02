using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class RankingPage : ContentPage
    {
        public RankingPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadRankingAsync();
        }

        private async Task LoadRankingAsync()
        {
            int myId = MainViewModel.Instance.CurrentUserId;
            if (myId == 0) return;

            // Pobieramy użytkownika głównego oraz listę zaakceptowanych znajomych
            var currentUser = await App.FirebaseCloud.GetUserByIdAsync(myId);
            var friends = await App.FirebaseCloud.GetFriendsAsync(myId);

            var participants = new List<User>();
            if (currentUser != null)
            {
                participants.Add(currentUser);
            }

            foreach (var f in friends)
            {
                if (!participants.Any(p => p.Id == f.Id))
                {
                    participants.Add(f);
                }
            }

            var rankingList = new List<RankingItem>();

            foreach (var user in participants)
            {
                var workouts = await App.FirebaseCloud.PullWorkoutsAsync(user.Id);
                int stepsSum = workouts.Sum(w => (int)(w.DistanceKm * 1300));

                rankingList.Add(new RankingItem
                {
                    User = user,
                    TotalSteps = stepsSum,
                    IsCurrentUser = (user.Id == myId)
                });
            }

            // Sortowanie malejąco wg liczby kroków
            var sortedList = rankingList.OrderByDescending(r => r.TotalSteps).ToList();

            for (int i = 0; i < sortedList.Count; i++)
            {
                sortedList[i].Rank = i + 1;
            }

            RankingCollectionView.ItemsSource = sortedList;
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}

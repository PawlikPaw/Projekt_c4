using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class RankingPage : ContentPage
    {
        private bool _isGlobal;

        public RankingPage(bool isGlobal = false)
        {
            InitializeComponent();
            _isGlobal = isGlobal;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadRankingAsync();
        }

        private async Task LoadRankingAsync()
        {
            int myId = MainViewModel.Instance.CurrentUserId;
            var participants = new List<User>();

            if (_isGlobal)
            {
                RankingTitleLabel.Text = "Globalny Ranking 🏆";

                var cloudUsers = await App.FirebaseCloud.GetAllUsersAsync();

                // Dodajemy siebie (zawsze widoczny w rankingu) oraz wszystkich publicznych (!IsPrivate)
                var currentUser = cloudUsers.FirstOrDefault(u => u.Id == myId);
                if (currentUser == null && myId > 0)
                {
                    currentUser = await App.FirebaseCloud.GetUserByIdAsync(myId);
                }

                if (currentUser != null)
                {
                    participants.Add(currentUser);
                }

                foreach (var u in cloudUsers)
                {
                    if (u.Id != myId && !u.IsPrivate)
                    {
                        if (!participants.Any(p => p.Id == u.Id))
                        {
                            participants.Add(u);
                        }
                    }
                }
            }
            else
            {
                RankingTitleLabel.Text = "Ranking Kroków 🏆";

                if (myId == 0) return;

                var currentUser = await App.FirebaseCloud.GetUserByIdAsync(myId);
                var friends = await App.FirebaseCloud.GetFriendsAsync(myId);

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
            }

            var rankingList = new List<RankingItem>();

            foreach (var user in participants)
            {
                var workouts = await App.FirebaseCloud.PullWorkoutsAsync(user.Id);
                int stepsSum = workouts.Where(w => !w.IsDownloaded).Sum(w => (int)(w.DistanceKm * 1300));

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

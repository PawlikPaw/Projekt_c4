using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;

namespace Projekt_c4.Views
{
    public partial class OtherUserProfilePage : ContentPage
    {
        private User? _targetUser;

        public OtherUserProfilePage(User user)
        {
            InitializeComponent();
            _targetUser = user;
            LoadUserData(user);
        }

        private async void LoadUserData(User user)
        {
            UserNameLabel.Text = user.FullName;
            UserEmailLabel.Text = user.Email;
            ProfileImage.Source = user.ProfileImageSource;

            int myId = ViewModels.MainViewModel.Instance.CurrentUserId;
            var cloudWorkouts = await App.FirebaseCloud.PullWorkoutsAsync(user.Id);
            var myWorkouts = myId > 0 ? await App.FirebaseCloud.PullWorkoutsAsync(myId) : new List<Workout>();

            var allWorkouts = cloudWorkouts
                .Where(w => !w.IsDownloaded)
                .GroupBy(w => new { w.Date, w.DistanceKm })
                .Select(g => g.First())
                .ToList();

            if (allWorkouts != null && allWorkouts.Any())
            {
                var sortedWorkouts = allWorkouts.OrderByDescending(w => w.Date).ToList();

                var workoutItems = sortedWorkouts.Select(w =>
                {
                    bool isDownloaded = myWorkouts.Any(mw => mw.IsDownloaded &&
                        (mw.RouteJson == w.RouteJson || (Math.Abs(mw.DistanceKm - w.DistanceKm) < 0.01 && mw.Duration == w.Duration)));

                    return new OtherUserWorkoutItem
                    {
                        Workout = w,
                        IsDownloadedByMe = isDownloaded
                    };
                }).ToList();

                WorkoutsCollectionView.ItemsSource = workoutItems;

                int totalSteps = sortedWorkouts.Where(w => !w.IsDownloaded).Sum(w => (int)(w.DistanceKm * 1300));
                TotalStepsLabel.Text = totalSteps.ToString("N0");
                MotivationalLabel.Text = GetMotivationalMessage(totalSteps);
            }
            else
            {
                WorkoutsCollectionView.ItemsSource = null;
                TotalStepsLabel.Text = "0";
                MotivationalLabel.Text = GetMotivationalMessage(0);
            }
        }

        private async void OnDownloadRouteTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is OtherUserWorkoutItem item)
            {
                var workoutToDownload = item.Workout;
                int myId = ViewModels.MainViewModel.Instance.CurrentUserId;
                if (myId == 0)
                {
                    await DisplayAlert("Uwaga", "Musisz być zalogowany, aby pobierać trasy.", "OK");
                    return;
                }

                var downloadedWorkout = new Workout
                {
                    UserId = myId,
                    Title = string.IsNullOrWhiteSpace(workoutToDownload.Title) ? "Pobrana Trasa" : workoutToDownload.Title,
                    Date = DateTime.Now,
                    DistanceKm = workoutToDownload.DistanceKm,
                    Duration = workoutToDownload.Duration,
                    PaceString = workoutToDownload.PaceString,
                    RouteJson = workoutToDownload.RouteJson,
                    IsDownloaded = true,
                    OriginalAuthor = _targetUser?.FullName ?? "Inny Użytkownik"
                };

                await App.FirebaseCloud.PushWorkoutAsync(downloadedWorkout);
                await ViewModels.MainViewModel.Instance.LoadWorkoutsAsync();

                item.IsDownloadedByMe = true;

                await DisplayAlert("Pobrano!", $"Pobrano trasę '{downloadedWorkout.Title}'. Znajdziesz ją w swoich trasach jako pobraną.", "OK");
            }
        }

        private string GetMotivationalMessage(int totalSteps)
        {
            if (totalSteps == 0) return "Rozpocznij swoją pierwszą trasę!";
            if (totalSteps < 10000) return "Świetny start! Oby tak dalej.";
            if (totalSteps < 50000) return "Dobra robota! Idziesz jak burza.";
            if (totalSteps < 100000) return "Prawdziwy weteran tras!";
            return "Niesamowite! Jesteś maszyną do biegania!";
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}

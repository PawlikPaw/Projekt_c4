using System;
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

            // Pobierz historię z chmury (Firebase)
            var cloudWorkouts = await App.FirebaseCloud.PullWorkoutsAsync(user.Id);

            var allWorkouts = cloudWorkouts
                .GroupBy(w => new { w.Date, w.DistanceKm })
                .Select(g => g.First())
                .ToList();

            if (allWorkouts != null && allWorkouts.Any())
            {
                var sortedWorkouts = allWorkouts.OrderByDescending(w => w.Date).ToList();
                WorkoutsCollectionView.ItemsSource = sortedWorkouts;

                // Pobrane trasy nie liczą się do całkowitej liczby kroków użytkownika!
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
            if (e.Parameter is Workout workoutToDownload)
            {
                int myId = ViewModels.MainViewModel.Instance.CurrentUserId;
                if (myId == 0)
                {
                    await DisplayAlert("Uwaga", "Musisz być zalogowany, aby pobierać trasy.", "OK");
                    return;
                }

                // Tworzymy kopię trasy przypisaną do aktualnego użytkownika i oznaczamy jako POBRANĄ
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

                // Zapisujemy trasę do Firebase pod kontem aktualnego użytkownika
                await App.FirebaseCloud.PushWorkoutAsync(downloadedWorkout);

                // Odświeżamy listę tras w ViewModelu (zostanie dodana do kolekcji bez wliczania do kroków)
                await ViewModels.MainViewModel.Instance.LoadWorkoutsAsync();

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

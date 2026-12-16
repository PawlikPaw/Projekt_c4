using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Projekt_c4.Models;

namespace Projekt_c4.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private static MainViewModel? _instance;
        public static MainViewModel Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new MainViewModel();
                return _instance;
            }
        }

        public ObservableCollection<Workout> Workouts { get; set; } = new ObservableCollection<Workout>();

        public IEnumerable<Workout> RecentWorkouts => Workouts.Where(w => !w.IsDownloaded);

        // Zmienna trzymająca imię aktualnie zalogowanego użytkownika
        private string _currentUserName = "Biegaczu";
        public string CurrentUserName
        {
            get => _currentUserName;
            set
            {
                _currentUserName = value;
                OnPropertyChanged();
            }
        }

        private string _profileImagePath = string.Empty;
        public string ProfileImagePath
        {
            get => _profileImagePath;
            set
            {
                _profileImagePath = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasProfileImage));
                OnPropertyChanged(nameof(HasNoProfileImage));
                OnPropertyChanged(nameof(ProfileImageSource));
            }
        }

        public bool HasProfileImage => !string.IsNullOrEmpty(ProfileImagePath);
        public bool HasNoProfileImage => string.IsNullOrEmpty(ProfileImagePath);

        public ImageSource ProfileImageSource
        {
            get
            {
                if (string.IsNullOrEmpty(ProfileImagePath))
                    return ImageSource.FromFile("default_avatar.png");

                if (ProfileImagePath.Length > 200)
                {
                    try
                    {
                        byte[] imageBytes = Convert.FromBase64String(ProfileImagePath);
                        if (imageBytes.Length > 100)
                        {
                            return ImageSource.FromStream(() => new System.IO.MemoryStream(imageBytes));
                        }
                    }
                    catch
                    {
                        return ImageSource.FromFile("default_avatar.png");
                    }
                }

                try
                {
                    if (System.IO.File.Exists(ProfileImagePath))
                    {
                        var fileInfo = new System.IO.FileInfo(ProfileImagePath);
                        if (fileInfo.Length > 100)
                        {
                            return ImageSource.FromFile(ProfileImagePath);
                        }
                    }
                }
                catch { }

                return ImageSource.FromFile("default_avatar.png");
            }
        }

        private int _currentUserId;
        public int CurrentUserId
        {
            get => _currentUserId;
            set
            {
                _currentUserId = value;
                IsLoggedIn = _currentUserId > 0;
            }
        }

        private bool _isLoggedIn;
        public bool IsLoggedIn
        {
            get => _isLoggedIn;
            set
            {
                _isLoggedIn = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotLoggedIn));
            }
        }

        public bool IsNotLoggedIn => !IsLoggedIn;

        private int _totalSteps;
        public int TotalSteps
        {
            get => _totalSteps;
            set
            {
                _totalSteps = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MotivationalMessage));
            }
        }

        public string MotivationalMessage
        {
            get
            {
                if (TotalSteps == 0) return "Rozpocznij swoją pierwszą trasę!";
                if (TotalSteps < 10000) return "Świetny start! Oby tak dalej.";
                if (TotalSteps < 50000) return "Dobra robota! Idziesz jak burza.";
                if (TotalSteps < 100000) return "Prawdziwy weteran tras!";
                return "Niesamowite! Jesteś maszyną do biegania!";
            }
        }

        public MainViewModel()
        {
            Workouts = new ObservableCollection<Workout>();

            // Wczytywanie zapisanej sesji (Persist)
            CurrentUserId = Microsoft.Maui.Storage.Preferences.Default.Get("CurrentUserId", 0);
            _currentUserName = Microsoft.Maui.Storage.Preferences.Default.Get("CurrentUserName", "Biegaczu");

            // Ustaw flagę logowania
            IsLoggedIn = CurrentUserId > 0;

            LoadWorkoutsAsync();
        }

        // Zaciąganie z bazy dla konkretnego użytkownika + pobieranie z chmury Firebase
        public async Task LoadWorkoutsAsync()
        {
            if (CurrentUserId == 0)
            {
                Workouts.Clear();
                return;
            }

            var user = await App.FirebaseCloud.GetUserByIdAsync(CurrentUserId);
            if (user != null)
            {
                ProfileImagePath = user.ProfileImagePath;
            }

            // Pociągnij od razu z chmury (Firebase)
            var cloudWorkouts = await App.FirebaseCloud.PullWorkoutsAsync(CurrentUserId);

            // Odśwież i wyświetl wszystko!
            Workouts.Clear();
            int stepsSum = 0;
            foreach (var workout in cloudWorkouts.OrderByDescending(w => w.Date))
            {
                Workouts.Add(workout);
                if (!workout.IsDownloaded)
                {
                    stepsSum += (int)(workout.DistanceKm * 1300);
                }
            }
            TotalSteps = stepsSum;
            OnPropertyChanged(nameof(RecentWorkouts));
        }

        public async Task DeleteWorkoutAsync(Workout workout)
        {
            if (workout == null) return;

            // Usuń z bazy Firebase
            await App.FirebaseCloud.DeleteWorkoutAsync(workout);

            // Usuń z widoku
            Workouts.Remove(workout);

            if (!workout.IsDownloaded)
            {
                TotalSteps -= (int)(workout.DistanceKm * 1300);
                if (TotalSteps < 0) TotalSteps = 0;
            }
            OnPropertyChanged(nameof(RecentWorkouts));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
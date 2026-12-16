using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Projekt_c4.Models;
using Projekt_c4.ViewModels;

namespace Projekt_c4.Views
{
    public partial class SavedRoutesPage : ContentPage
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

        private bool _hasRoutes = false;
        public bool HasRoutes
        {
            get => _hasRoutes;
            set
            {
                _hasRoutes = value;
                OnPropertyChanged();
            }
        }

        private List<WorkoutSelectionItem> _routeItems = new List<WorkoutSelectionItem>();

        public SavedRoutesPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadRoutesAsync();
        }

        private async Task LoadRoutesAsync()
        {
            if (MainViewModel.Instance != null && MainViewModel.Instance.IsLoggedIn)
            {
                await MainViewModel.Instance.LoadWorkoutsAsync();
                _routeItems = MainViewModel.Instance.Workouts
                    .Select(w => new WorkoutSelectionItem { Workout = w })
                    .ToList();
                HasRoutes = _routeItems.Count > 0;
                RoutesCollectionView.ItemsSource = _routeItems;
            }
            else
            {
                HasRoutes = false;
            }
        }

        private void OnToggleEditModeClicked(object sender, EventArgs e)
        {
            IsEditMode = true;
        }

        private void OnCancelEditModeClicked(object sender, EventArgs e)
        {
            IsEditMode = false;
            foreach (var item in _routeItems)
            {
                item.IsSelected = false;
            }
        }

        private async void OnConfirmDeleteRoutesClicked(object sender, EventArgs e)
        {
            var selectedItems = _routeItems.Where(i => i.IsSelected).ToList();
            if (!selectedItems.Any())
            {
                await DisplayAlert("Uwaga", "Zaznacz przynajmniej jedną trasę do usunięcia.", "OK");
                return;
            }

            bool confirm = await DisplayAlert("Potwierdzenie", $"Czy na pewno chcesz usunąć zaznaczone trasy ({selectedItems.Count})?", "Tak", "Nie");
            if (!confirm) return;

            foreach (var item in selectedItems)
            {
                await MainViewModel.Instance.DeleteWorkoutAsync(item.Workout);
            }

            IsEditMode = false;
            await LoadRoutesAsync();
            await DisplayAlert("Sukces", "Usunięto zaznaczone trasy.", "OK");
        }

        private async void OnRouteTapped(object sender, TappedEventArgs e)
        {
            if (IsEditMode) return;

            if (e.Parameter is Workout selectedWorkout)
            {
                await Navigation.PushModalAsync(new RouteDetailsPage(selectedWorkout));
            }
        }

        private async void OnEditTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is Workout workoutToEdit)
            {
                string newTitle = await DisplayPromptAsync("Edycja", "Podaj nową nazwę dla tego treningu:", "Zapisz", "Anuluj", null, -1, null, workoutToEdit.Title);

                if (!string.IsNullOrWhiteSpace(newTitle) && newTitle != workoutToEdit.Title)
                {
                    workoutToEdit.Title = newTitle;
                    await App.FirebaseCloud.PushWorkoutAsync(workoutToEdit);
                    await LoadRoutesAsync();
                }
            }
        }

        private async void OnDeleteTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is Workout workoutToDelete)
            {
                bool answer = await DisplayAlert("Usuwanie", "Czy na pewno chcesz usunąć ten bieg?", "Tak", "Nie");
                if (answer)
                {
                    await MainViewModel.Instance.DeleteWorkoutAsync(workoutToDelete);
                    await LoadRoutesAsync();
                }
            }
        }

        private void OnGoToLoginClicked(object sender, EventArgs e)
        {
            Shell.Current.GoToAsync("//ProfileTab");
        }
    }
}

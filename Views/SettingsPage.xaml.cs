using System;
using System.IO;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
#if ANDROID || IOS || MACCATALYST || WINDOWS
using Microsoft.Maui.Graphics.Platform;
#endif
using Projekt_c4.Models;
using Projekt_c4.ViewModels;
using Plugin.Fingerprint;
using Plugin.Fingerprint.Abstractions;

namespace Projekt_c4.Views
{
    public partial class SettingsPage : ContentPage
    {
        private User _currentUser = null!;

        private string _oldEmail = string.Empty;
        private string _oldPassword = string.Empty;

        public SettingsPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            int userId = MainViewModel.Instance.CurrentUserId;
            if (userId > 0)
            {
                _currentUser = await App.FirebaseCloud.GetUserByIdAsync(userId);
                if (_currentUser != null)
                {
                    FirstNameEntry.Text = _currentUser.FirstName;
                    LastNameEntry.Text = _currentUser.LastName;
                    EmailEntry.Text = _currentUser.Email;
                    UseBiometricsCheckbox.IsChecked = _currentUser.UseBiometrics;
                    IsPrivateCheckbox.IsChecked = _currentUser.IsPrivate;

                    _oldEmail = _currentUser.Email;
                    _oldPassword = _currentUser.PasswordHash;

                    if (!string.IsNullOrEmpty(_currentUser.ProfileImagePath))
                    {
                        if (_currentUser.ProfileImagePath.Length > 200)
                        {
                            // Ładowanie obrazka z Base64 (Firebase)
                            byte[] imageBytes = Convert.FromBase64String(_currentUser.ProfileImagePath);
                            ProfileImage.Source = ImageSource.FromStream(() => new MemoryStream(imageBytes));
                        }
                        else
                        {
                            ProfileImage.Source = _currentUser.ProfileImagePath;
                        }

                        ProfileImage.IsVisible = true;
                        ProfileEmoji.IsVisible = false;
                        ProfileDarkOverlay.IsVisible = true;
                    }
                }
            }

            // Inicjalizacja motywu
            ThemeSwitch.IsToggled = Application.Current?.UserAppTheme == AppTheme.Light;

            int stepGoal = Microsoft.Maui.Storage.Preferences.Default.Get("DailyStepGoal", 10000);
            StepGoalDisplay.Text = stepGoal.ToString("N0");
            StepGoalEntry.Text = stepGoal.ToString();
        }

        private void OnOpenStepGoalOverlayTapped(object sender, EventArgs e)
        {
            StepGoalOverlay.IsVisible = true;
            StepGoalEntry.Focus(); // Automatycznie wysuwa klawiaturę
        }

        private void OnCloseStepGoalOverlayTapped(object sender, EventArgs e)
        {
            StepGoalOverlay.IsVisible = false;
            string rawText = StepGoalEntry.Text?.Replace(" ", "").Replace(",", "") ?? "";
            if (int.TryParse(rawText, out int newGoal) && newGoal > 0)
            {
                StepGoalDisplay.Text = newGoal.ToString("N0");
                StepGoalEntry.Text = newGoal.ToString(); // KRYTYCZNE DLA PÓŹNIEJSZEGO ODCZYTU
            }
        }

        private async void OnChangeProfilePictureTapped(object sender, EventArgs e)
        {
            try
            {
                var result = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
                {
                    Title = "Wybierz nowe zdjęcie profilowe"
                });

                if (result != null && _currentUser != null)
                {
                    using var stream = await result.OpenReadAsync();
                    using var memoryStream = new MemoryStream();

#if ANDROID || IOS || MACCATALYST || WINDOWS
                    Microsoft.Maui.Graphics.IImage image = Microsoft.Maui.Graphics.Platform.PlatformImage.FromStream(stream);
                    if (image != null)
                    {
                        var newImage = image.Downsize(200, 200, true);
                        newImage.Save(memoryStream, Microsoft.Maui.Graphics.ImageFormat.Jpeg, 0.7f);
                    }
                    else
                    {
                        await stream.CopyToAsync(memoryStream);
                    }
#else
                    await stream.CopyToAsync(memoryStream);
#endif
                    byte[] imageBytes = memoryStream.ToArray();
                    string base64String = Convert.ToBase64String(imageBytes);

                    _currentUser.ProfileImagePath = base64String;
                    await App.FirebaseCloud.UpdateUserAsync(_currentUser);

                    // Aktualizacja ViewModelu od razu
                    MainViewModel.Instance.ProfileImagePath = base64String;

                    // Aktualizacja obecnego okna Settings
                    ProfileImage.Source = ImageSource.FromStream(() => new MemoryStream(imageBytes));
                    ProfileImage.IsVisible = true;
                    ProfileEmoji.IsVisible = false;
                    ProfileDarkOverlay.IsVisible = true;
                }
            }
            catch (Exception)
            {
                await DisplayAlert("Błąd", "Nie udało się otworzyć galerii. Sprawdź uprawnienia.", "OK");
            }
        }

        private async void OnBackTapped(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private void OnThemeSwitchToggled(object sender, ToggledEventArgs e)
        {
            if (Application.Current != null)
            {
                Application.Current.UserAppTheme = e.Value ? AppTheme.Light : AppTheme.Dark;
            }
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            if (_currentUser == null) return;

            // Zapis danych osobowych
            _currentUser.FirstName = FirstNameEntry.Text?.Trim() ?? "";
            _currentUser.LastName = LastNameEntry.Text?.Trim() ?? "";
            _currentUser.Email = EmailEntry.Text?.Trim() ?? "";
            _currentUser.IsPrivate = IsPrivateCheckbox.IsChecked;

            bool credentialsChanged = (_currentUser.Email != _oldEmail);

            // Zapis hasła
            if (!string.IsNullOrWhiteSpace(PasswordEntry.Text))
            {
                _currentUser.PasswordHash = PasswordEntry.Text;
                credentialsChanged = true;
            }

            // Obsługa biometrii
            if (UseBiometricsCheckbox.IsChecked)
            {
                // Jeśli biometria jest włączana PO RAZ PIERWSZY lub ZMIENIONO DANE LOGOWANIA
                if (!_currentUser.UseBiometrics || credentialsChanged)
                {
                    var request = new AuthenticationRequestConfiguration("Uwierzytelnianie", "Przyłóż palec, aby powiązać odcisk z nowymi danymi.");
                    var result = await CrossFingerprint.Current.AuthenticateAsync(request);

                    if (result.Authenticated)
                    {
                        _currentUser.UseBiometrics = true;
                        Microsoft.Maui.Storage.Preferences.Default.Set("BiometricUserEmail", _currentUser.Email);
                        Microsoft.Maui.Storage.Preferences.Default.Set("BiometricUserPassword", _currentUser.PasswordHash);
                    }
                    else
                    {
                        UseBiometricsCheckbox.IsChecked = false;
                        _currentUser.UseBiometrics = false;
                        await DisplayAlert("Uwaga", "Nie udało się przypisać odcisku palca. Ustawienie cofnięto.", "OK");
                        return; // Blokujemy zapis, jeśli autoryzacja się nie powiodła
                    }
                }
            }
            else
            {
                _currentUser.UseBiometrics = false;
                Microsoft.Maui.Storage.Preferences.Default.Remove("BiometricUserEmail");
                Microsoft.Maui.Storage.Preferences.Default.Remove("BiometricUserPassword");
            }

            // Wysyłamy zmianę danych do Chmury (Firebase)
            await App.FirebaseCloud.UpdateUserAsync(_currentUser);

            MainViewModel.Instance.CurrentUserName = _currentUser.FirstName;
            Microsoft.Maui.Storage.Preferences.Default.Set("CurrentUserName", _currentUser.FirstName);

            // Zapis celu biegowego
            string rawGoal = StepGoalEntry.Text?.Replace(" ", "").Replace(",", "") ?? "";
            if (int.TryParse(rawGoal, out int newGoal) && newGoal > 0)
            {
                Microsoft.Maui.Storage.Preferences.Default.Set("DailyStepGoal", newGoal);
                // "Ręczne" wywołanie zmiany wewnątrz działającego ViewModelu aby apka zauważyła natychmiast
                MainViewModel.Instance.TotalSteps = MainViewModel.Instance.TotalSteps;
            }

            await DisplayAlert("Sukces", "Twoje ustawienia zostały zaktualizowane.", "OK");
            await Navigation.PopModalAsync();
        }

        private void OnDeleteAccountTapped(object sender, EventArgs e)
        {
            DeleteAccountOverlay.IsVisible = true;
            ConfirmDeleteCheckbox.IsChecked = false;
            DeletePasswordEntry.Text = string.Empty;
        }

        private void OnCancelDeleteTapped(object sender, EventArgs e)
        {
            DeleteAccountOverlay.IsVisible = false;
        }

        private async void OnConfirmDeleteTapped(object sender, EventArgs e)
        {
            if (!ConfirmDeleteCheckbox.IsChecked)
            {
                await DisplayAlert("Uwaga", "Musisz potwierdzić, że rozumiesz konsekwencje zaznaczając pole wyboru.", "OK");
                return;
            }

            if (DeletePasswordEntry.Text != _currentUser.PasswordHash)
            {
                await DisplayAlert("Błąd", "Nieprawidłowe hasło. Odmowa dostępu.", "OK");
                return;
            }

            // Usunięcie z bazy Firebase
            await App.FirebaseCloud.DeleteUserWorkoutsAsync(_currentUser.Id);
            await App.FirebaseCloud.DeleteUserAsync(_currentUser.Id);

            // Całkowite czyszczenie sesji i pamięci telefonu
            Microsoft.Maui.Storage.Preferences.Default.Remove("CurrentUserId");
            Microsoft.Maui.Storage.Preferences.Default.Remove("CurrentUserName");
            Microsoft.Maui.Storage.Preferences.Default.Remove("BiometricUserEmail");
            Microsoft.Maui.Storage.Preferences.Default.Remove("BiometricUserPassword");

            MainViewModel.Instance.CurrentUserName = "Biegaczu";
            MainViewModel.Instance.CurrentUserId = 0;
            MainViewModel.Instance.Workouts.Clear();
            MainViewModel.Instance.TotalSteps = 0;

            await DisplayAlert("Konto usunięte", "Twoje konto oraz wszystkie zapisane trasy zostały bezpowrotnie usunięte.", "OK");

            DeleteAccountOverlay.IsVisible = false;

            // Cofnij do profilu, z którego (dzięki wylogowaniu sesji) natychmiast wyskoczy ekran logowania
            await Navigation.PopModalAsync();
        }
    }
}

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

                    ProfileImage.Source = _currentUser.ProfileImageSource;
                    ProfileDarkOverlay.IsVisible = true;
                }
            }

            // Inicjalizacja motywu
            ThemeSwitch.Toggled -= OnThemeSwitchToggled;
            var activeTheme = Application.Current?.RequestedTheme ?? AppTheme.Dark;
            ThemeSwitch.IsToggled = (activeTheme == AppTheme.Light);
            ThemeSwitch.Toggled += OnThemeSwitchToggled;

            int defaultGoal = _currentUser?.DailyStepGoal > 0 ? _currentUser.DailyStepGoal : 10000;
            int stepGoal = Microsoft.Maui.Storage.Preferences.Default.Get($"DailyStepGoal_{userId}", defaultGoal);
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

            string newFirstName = FirstNameEntry.Text?.Trim() ?? "";
            string newLastName = LastNameEntry.Text?.Trim() ?? "";
            string newEmail = EmailEntry.Text?.Trim() ?? "";

            bool emailChanged = (!string.IsNullOrEmpty(newEmail) && newEmail != _oldEmail);
            bool passwordChanged = false;

            string newPasswordHash = _currentUser.PasswordHash;
            if (!string.IsNullOrWhiteSpace(PasswordEntry.Text))
            {
                newPasswordHash = PasswordEntry.Text;
                passwordChanged = true;
            }

            bool credentialsChanged = emailChanged || passwordChanged;

            _currentUser.FirstName = newFirstName;
            _currentUser.LastName = newLastName;
            _currentUser.Email = newEmail;
            _currentUser.PasswordHash = newPasswordHash;
            _currentUser.IsPrivate = IsPrivateCheckbox.IsChecked;

            // Obsługa wymuszonej aktualizacji biometrii
            bool wantsBiometrics = UseBiometricsCheckbox.IsChecked || _currentUser.UseBiometrics;

            if (wantsBiometrics)
            {
                if (credentialsChanged || !_currentUser.UseBiometrics)
                {
                    string promptMsg = credentialsChanged
                        ? "Zmieniono dane logowania. Wymagana autoryzacja odciskiem palca, aby zaktualizować dane biometryczne."
                        : "Przyłóż palec, aby włączyć logowanie odciskiem.";

                    var request = new AuthenticationRequestConfiguration("Aktualizacja Biometrii", promptMsg);
                    var result = await CrossFingerprint.Current.AuthenticateAsync(request);

                    if (result.Authenticated)
                    {
                        _currentUser.UseBiometrics = true;
                        UseBiometricsCheckbox.IsChecked = true;

                        // Wymuszona natychmiastowa aktualizacja zapisanych danych biometrycznych
                        Microsoft.Maui.Storage.Preferences.Default.Set("BiometricUserEmail", _currentUser.Email);
                        Microsoft.Maui.Storage.Preferences.Default.Set("BiometricUserPassword", _currentUser.PasswordHash);
                    }
                    else
                    {
                        _currentUser.UseBiometrics = false;
                        UseBiometricsCheckbox.IsChecked = false;
                        Microsoft.Maui.Storage.Preferences.Default.Remove("BiometricUserEmail");
                        Microsoft.Maui.Storage.Preferences.Default.Remove("BiometricUserPassword");

                        if (credentialsChanged)
                        {
                            await DisplayAlert("Uwaga", "Dane logowania zostały zmienione, ale nie potwierdzono ich odciskiem. Logowanie biometryczne zostało wyłączone.", "OK");
                        }
                        else
                        {
                            await DisplayAlert("Uwaga", "Nie udało się przypisać odcisku palca. Ustawienie biometrii wyłączono.", "OK");
                        }
                    }
                }
                else
                {
                    // Biometria włączona i dane się nie zmieniły -> gwarancja aktualności zapisanych w Preferences danych
                    Microsoft.Maui.Storage.Preferences.Default.Set("BiometricUserEmail", _currentUser.Email);
                    Microsoft.Maui.Storage.Preferences.Default.Set("BiometricUserPassword", _currentUser.PasswordHash);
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

            // Aktualizacja zmiennych lokalnych
            _oldEmail = _currentUser.Email;
            _oldPassword = _currentUser.PasswordHash;

            MainViewModel.Instance.CurrentUserName = _currentUser.FirstName;
            Microsoft.Maui.Storage.Preferences.Default.Set("CurrentUserName", _currentUser.FirstName);

            // Zapis celu biegowego
            string rawGoal = StepGoalEntry.Text?.Replace(" ", "").Replace(",", "") ?? "";
            if (int.TryParse(rawGoal, out int newGoal) && newGoal > 0)
            {
                _currentUser.DailyStepGoal = newGoal;
                Microsoft.Maui.Storage.Preferences.Default.Set($"DailyStepGoal_{_currentUser.Id}", newGoal);
            }

            PasswordEntry.Text = string.Empty;

            MainViewModel.Instance.TotalSteps = MainViewModel.Instance.TotalSteps;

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

using Microsoft.Maui.Controls;

namespace Projekt_c4.Models
{
    public class OtherUserWorkoutItem : BindableObject
    {
        public Workout Workout { get; set; } = new Workout();

        private bool _isDownloadedByMe;
        public bool IsDownloadedByMe
        {
            get => _isDownloadedByMe;
            set
            {
                _isDownloadedByMe = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotDownloadedByMe));
            }
        }

        public bool IsNotDownloadedByMe => !IsDownloadedByMe;
    }
}

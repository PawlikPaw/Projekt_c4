using Microsoft.Maui.Controls;

namespace Projekt_c4.Models
{
    public class UserSelectionItem : BindableObject
    {
        public User User { get; set; } = new User();

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }
    }

    public class WorkoutSelectionItem : BindableObject
    {
        public Workout Workout { get; set; } = new Workout();

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }
    }
}

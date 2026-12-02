using Microsoft.Maui.Controls;

namespace Projekt_c4.Models
{
    public class RankingItem
    {
        public int Rank { get; set; }
        public User User { get; set; } = new User();
        public int TotalSteps { get; set; }
        public bool IsCurrentUser { get; set; }

        public string RankDisplay => Rank switch
        {
            1 => "🥇",
            2 => "🥈",
            3 => "🥉",
            _ => $"#{Rank}"
        };

        public string TotalStepsDisplay => $"{TotalSteps:N0} kroków";
    }
}

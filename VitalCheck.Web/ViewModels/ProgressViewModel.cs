using VitalCheck.Web.Models;

namespace VitalCheck.Web.ViewModels
{
    public class ProgressViewModel
    {
        public ClientProfile? ActiveClient { get; set; }
        public List<ClientProfile> AvailableClients { get; set; } = new();
        public List<Assessment> Assessments { get; set; } = new(); // Newest first
        public Assessment? SelectedAssessment { get; set; }

        public int TotalAssessments => Assessments.Count;

        public decimal? WeightDelta => Assessments.Count >= 2
            ? Math.Round(Assessments.First().Weight - Assessments.Last().Weight, 1)
            : null;

        public decimal? BmiDelta => Assessments.Count >= 2
            ? Math.Round(Assessments.First().BMI - Assessments.Last().BMI, 1)
            : null;

        public decimal AverageSleep => Assessments.Count > 0
            ? Math.Round(Assessments.Average(a => a.SleepHours), 1)
            : 0m;

        public decimal AverageWater => Assessments.Count > 0
            ? Math.Round(Assessments.Average(a => a.WaterIntake), 1)
            : 0m;
    }
}

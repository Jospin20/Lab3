using VitalCheck.Web.Models;

namespace VitalCheck.Web.ViewModels
{
    public class DashboardViewModel
    {
        public bool IsAuthenticated { get; set; }
        public User? CurrentUser { get; set; }
        public ClientProfile? ActiveClient { get; set; }
        public List<ClientProfile> ManagedClients { get; set; } = new();
        public Assessment? LatestAssessment { get; set; }
        public List<Assessment> RecentAssessments { get; set; } = new();
        public List<FitnessGoal> ActiveGoals { get; set; } = new();

        public int TotalClientsCount { get; set; }
        public int TotalAssessmentsCount { get; set; }
        public int ActiveGoalsCount { get; set; }
        public int CompletedGoalsCount { get; set; }

        public int? EstimatedBmr => LatestAssessment != null && ActiveClient != null
            ? Assessment.CalculateBMR(LatestAssessment.Weight, LatestAssessment.Height, LatestAssessment.Age, ActiveClient.Sex)
            : null;

        public int? EstimatedTdee => EstimatedBmr.HasValue && LatestAssessment != null
            ? Assessment.CalculateTDEE(EstimatedBmr.Value, LatestAssessment.ActivityLevel)
            : null;

        public decimal? RecommendedWater => LatestAssessment != null
            ? Assessment.CalculateRecommendedWater(LatestAssessment.Weight)
            : null;
    }
}

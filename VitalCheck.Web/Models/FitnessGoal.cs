using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VitalCheck.Web.Models
{
    /// <summary>
    /// Represents a quantifiable fitness goal or wellness milestone for a client.
    /// Maps to the FitnessGoals table in VitalCheckDB.
    /// </summary>
    [Table("FitnessGoals")]
    public class FitnessGoal
    {
        [Key]
        public int GoalID { get; set; }

        [Required(ErrorMessage = "Please select a client profile.")]
        [Display(Name = "Client")]
        public int ClientID { get; set; }

        [Required(ErrorMessage = "Goal description is required (e.g., 'Reach target weight of 70 kg').")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Description must be between 3 and 200 characters.")]
        [Display(Name = "Goal Description")]
        public string GoalDescription { get; set; } = string.Empty;

        [Required(ErrorMessage = "Target value is required.")]
        [Range(0.1, 9999.99, ErrorMessage = "Target value must be greater than 0 and up to 9,999.99.")]
        [Column(TypeName = "decimal(6,2)")]
        [Display(Name = "Target Value")]
        public decimal TargetValue { get; set; }

        [Required(ErrorMessage = "Current value is required.")]
        [Range(0, 9999.99, ErrorMessage = "Current value must be between 0 and 9,999.99.")]
        [Column(TypeName = "decimal(6,2)")]
        [Display(Name = "Current Value")]
        public decimal CurrentValue { get; set; }

        [Required(ErrorMessage = "Unit is required.")]
        [StringLength(20)]
        public string Unit { get; set; } = "kg";

        [Required(ErrorMessage = "Target deadline is required.")]
        [DataType(DataType.Date)]
        [Column(TypeName = "date")]
        [Display(Name = "Target Date")]
        public DateTime TargetDate { get; set; } = DateTime.Today.AddMonths(1);

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "In Progress"; // "In Progress", "Completed", "Cancelled"

        [Display(Name = "Date Created")]
        public DateTime DateCreated { get; set; } = DateTime.Now;

        // Navigation property
        [ForeignKey(nameof(ClientID))]
        public ClientProfile? ClientProfile { get; set; }

        public static readonly string[] ValidStatuses = { "In Progress", "Completed", "Cancelled" };
        public static readonly string[] SuggestedUnits = { "kg", "steps", "hours", "L", "workouts", "km", "mins" };

        [NotMapped]
        public int DaysRemaining => (TargetDate.Date - DateTime.Today).Days;

        [NotMapped]
        public bool IsOverdue => DaysRemaining < 0 && string.Equals(Status, "In Progress", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Calculates progress towards the goal (0 to 100%).
        /// Handles both increasing targets (steps, hours, km) and decreasing targets (kg).
        /// </summary>
        public int CalculateProgressPercentage(decimal? baselineStartingValue = null)
        {
            if (string.Equals(Status, "Completed", StringComparison.OrdinalIgnoreCase)) return 100;
            if (TargetValue <= 0) return 0;

            if (baselineStartingValue.HasValue && baselineStartingValue.Value != TargetValue)
            {
                decimal totalSpan = Math.Abs(TargetValue - baselineStartingValue.Value);
                decimal progressSpan = Math.Abs(CurrentValue - baselineStartingValue.Value);
                if (totalSpan <= 0) return 100;
                return Math.Clamp((int)Math.Round((progressSpan / totalSpan) * 100m), 0, 100);
            }

            if (CurrentValue == TargetValue) return 100;

            if (TargetValue > 0 && CurrentValue > 0)
            {
                if (CurrentValue >= TargetValue && !string.Equals(Unit, "kg", StringComparison.OrdinalIgnoreCase))
                    return 100;

                if (string.Equals(Unit, "kg", StringComparison.OrdinalIgnoreCase))
                {
                    if (CurrentValue <= TargetValue) return 100;
                    // For weight reduction without an explicit baseline, reflect proximity to target
                    return Math.Clamp((int)Math.Round((TargetValue / CurrentValue) * 100m), 0, 100);
                }

                return Math.Clamp((int)Math.Round((CurrentValue / TargetValue) * 100m), 0, 100);
            }

            return 0;
        }
    }
}

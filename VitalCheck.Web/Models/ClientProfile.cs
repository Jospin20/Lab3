using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VitalCheck.Web.Models
{
    /// <summary>
    /// Represents a client health profile.
    /// Linked to a User (for Individuals) or an Instructor (for Fitness Instructors managing clients).
    /// Maps to the ClientProfiles table in VitalCheckDB.
    /// </summary>
    [Table("ClientProfiles")]
    public class ClientProfile
    {
        [Key]
        public int ClientID { get; set; }

        public int? UserID { get; set; }

        public int? InstructorID { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Age is required.")]
        [Range(5, 120, ErrorMessage = "Age must be between 5 and 120 years.")]
        public int Age { get; set; }

        [Required(ErrorMessage = "Biological sex is required.")]
        [StringLength(20)]
        public string Sex { get; set; } = "Male"; // "Male", "Female", "Other"

        [Required(ErrorMessage = "Height is required.")]
        [Range(50, 260, ErrorMessage = "Height must be between 50 cm and 260 cm.")]
        [Column(TypeName = "decimal(5,2)")]
        [Display(Name = "Height (cm)")]
        public decimal Height { get; set; }

        [Required(ErrorMessage = "Weight is required.")]
        [Range(20, 350, ErrorMessage = "Weight must be between 20 kg and 350 kg.")]
        [Column(TypeName = "decimal(5,2)")]
        [Display(Name = "Weight (kg)")]
        public decimal Weight { get; set; }

        [Display(Name = "Date Created")]
        public DateTime DateCreated { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey(nameof(UserID))]
        public User? User { get; set; }

        [ForeignKey(nameof(InstructorID))]
        public User? Instructor { get; set; }

        public ICollection<Assessment> Assessments { get; set; } = new List<Assessment>();
        public ICollection<FitnessGoal> FitnessGoals { get; set; } = new List<FitnessGoal>();

        // Calculated helpers
        [NotMapped]
        public decimal HeightInMeters => Height > 0 ? Math.Round(Height / 100.0m, 2) : 0m;

        [NotMapped]
        public decimal CurrentBmi => Assessment.CalculateBMI(Weight, Height);

        [NotMapped]
        public string CurrentBmiCategory => Assessment.DetermineBMICategory(CurrentBmi, Age);

        [NotMapped]
        public string DisplayText => $"{FullName} (Age {Age}, {Sex})";
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VitalCheck.Web.Models
{
    /// <summary>
    /// Represents a registered application user (Individual or Fitness Instructor).
    /// Maps to the Users table in VitalCheckDB.
    /// </summary>
    [Table("Users")]
    public class User
    {
        [Key]
        public int UserID { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a role.")]
        [StringLength(50)]
        [Display(Name = "Account Role")]
        public string UserRole { get; set; } = "Individual"; // "Individual" or "Instructor"

        [Display(Name = "Date Registered")]
        public DateTime DateRegistered { get; set; } = DateTime.Now;

        // Navigation properties
        public ICollection<ClientProfile> PersonalProfiles { get; set; } = new List<ClientProfile>();
        public ICollection<ClientProfile> ManagedClients { get; set; } = new List<ClientProfile>();

        [NotMapped]
        public bool IsInstructor => string.Equals(UserRole, "Instructor", StringComparison.OrdinalIgnoreCase);

        [NotMapped]
        public bool IsIndividual => string.Equals(UserRole, "Individual", StringComparison.OrdinalIgnoreCase);
    }
}

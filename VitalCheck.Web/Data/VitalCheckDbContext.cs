using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Models;

namespace VitalCheck.Web.Data
{
    /// <summary>
    /// Entity Framework Core DbContext for the VitalCheckDB relational database.
    /// Uses parameterized queries automatically to prevent SQL injection.
    /// </summary>
    public class VitalCheckDbContext : DbContext
    {
        public VitalCheckDbContext(DbContextOptions<VitalCheckDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<ClientProfile> ClientProfiles => Set<ClientProfile>();
        public DbSet<Assessment> Assessments => Set<Assessment>();
        public DbSet<FitnessGoal> FitnessGoals => Set<FitnessGoal>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Users configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(u => u.UserID);
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.DateRegistered).HasDefaultValueSql("GETDATE()");
            });

            // ClientProfiles configuration with two distinct FK paths to Users
            modelBuilder.Entity<ClientProfile>(entity =>
            {
                entity.ToTable("ClientProfiles");
                entity.HasKey(c => c.ClientID);
                entity.Property(c => c.DateCreated).HasDefaultValueSql("GETDATE()");

                entity.HasOne(c => c.User)
                      .WithMany(u => u.PersonalProfiles)
                      .HasForeignKey(c => c.UserID)
                      .OnDelete(DeleteBehavior.SetNull)
                      .HasConstraintName("FK_ClientProfiles_User");

                entity.HasOne(c => c.Instructor)
                      .WithMany(u => u.ManagedClients)
                      .HasForeignKey(c => c.InstructorID)
                      .OnDelete(DeleteBehavior.NoAction)
                      .HasConstraintName("FK_ClientProfiles_Instructor");
            });

            // Assessments configuration (1 ClientProfile -> Many Assessments, Cascade Delete)
            modelBuilder.Entity<Assessment>(entity =>
            {
                entity.ToTable("Assessments");
                entity.HasKey(a => a.AssessmentID);
                entity.Property(a => a.AssessmentDate).HasDefaultValueSql("GETDATE()");

                entity.HasOne(a => a.ClientProfile)
                      .WithMany(c => c.Assessments)
                      .HasForeignKey(a => a.ClientID)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("FK_Assessments_Client");
            });

            // FitnessGoals configuration (1 ClientProfile -> Many FitnessGoals, Cascade Delete)
            modelBuilder.Entity<FitnessGoal>(entity =>
            {
                entity.ToTable("FitnessGoals");
                entity.HasKey(g => g.GoalID);
                entity.Property(g => g.Unit).HasDefaultValue("kg");
                entity.Property(g => g.Status).HasDefaultValue("In Progress");
                entity.Property(g => g.DateCreated).HasDefaultValueSql("GETDATE()");

                entity.HasOne(g => g.ClientProfile)
                      .WithMany(c => c.FitnessGoals)
                      .HasForeignKey(g => g.ClientID)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("FK_FitnessGoals_Client");
            });
        }
    }
}

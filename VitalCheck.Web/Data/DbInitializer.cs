using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Models;

namespace VitalCheck.Web.Data
{
    /// <summary>
    /// Ensures VitalCheckDB and its tables exist and seeds realistic sample records
    /// for testing and examiner demonstration.
    /// </summary>
    public static class DbInitializer
    {
        public static void Initialize(VitalCheckDbContext context)
        {
            // Creates VitalCheckDB and tables if they do not exist yet
            context.Database.EnsureCreated();

            // Seed demo records only if the demo accounts are not yet present
            bool hasDemoCoach = context.Users.Any(u => u.Email == "coach@vitalcheck.com");
            bool hasDemoUser = context.Users.Any(u => u.Email == "alex@vitalcheck.com");

            if (hasDemoCoach && hasDemoUser)
            {
                return;
            }

            string demoHash = PasswordHasher.HashPassword("Password123");

            // 1. Seed Demo Fitness Instructor + 3 Managed Clients
            if (!hasDemoCoach)
            {
                var coach = new User
                {
                    FullName = "Coach Sarah Moyo",
                    Email = "coach@vitalcheck.com",
                    PasswordHash = demoHash,
                    UserRole = "Instructor",
                    DateRegistered = DateTime.Now.AddDays(-60)
                };
                context.Users.Add(coach);
                context.SaveChanges();

                var client1 = new ClientProfile
                {
                    InstructorID = coach.UserID,
                    FullName = "David Ncube",
                    Age = 32,
                    Sex = "Male",
                    Height = 178.00m,
                    Weight = 82.00m,
                    DateCreated = DateTime.Now.AddDays(-45)
                };

                var client2 = new ClientProfile
                {
                    InstructorID = coach.UserID,
                    FullName = "Grace Banda",
                    Age = 27,
                    Sex = "Female",
                    Height = 165.00m,
                    Weight = 62.50m,
                    DateCreated = DateTime.Now.AddDays(-30)
                };

                var client3 = new ClientProfile
                {
                    InstructorID = coach.UserID,
                    FullName = "Liam Chikwanda",
                    Age = 15,
                    Sex = "Male",
                    Height = 168.00m,
                    Weight = 58.00m,
                    DateCreated = DateTime.Now.AddDays(-14)
                };

                context.ClientProfiles.AddRange(client1, client2, client3);
                context.SaveChanges();

                // Seed Assessments for David (showing weight & BMI improvement)
                var d1 = new Assessment
                {
                    ClientID = client1.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-40),
                    Age = 32,
                    Height = 178.00m,
                    Weight = 88.00m,
                    ActivityLevel = "Sedentary",
                    SleepHours = 6.0m,
                    WaterIntake = 1.6m
                };
                d1.ComputeDiagnostics(client1.Sex);

                var d2 = new Assessment
                {
                    ClientID = client1.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-20),
                    Age = 32,
                    Height = 178.00m,
                    Weight = 85.00m,
                    ActivityLevel = "Lightly Active",
                    SleepHours = 7.0m,
                    WaterIntake = 2.4m
                };
                d2.ComputeDiagnostics(client1.Sex);

                var d3 = new Assessment
                {
                    ClientID = client1.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-3),
                    Age = 32,
                    Height = 178.00m,
                    Weight = 82.00m,
                    ActivityLevel = "Moderately Active",
                    SleepHours = 7.5m,
                    WaterIntake = 2.9m
                };
                d3.ComputeDiagnostics(client1.Sex);

                // Seed Assessment for Grace (Normal weight)
                var g1 = new Assessment
                {
                    ClientID = client2.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-7),
                    Age = 27,
                    Height = 165.00m,
                    Weight = 62.50m,
                    ActivityLevel = "Very Active",
                    SleepHours = 8.0m,
                    WaterIntake = 2.5m
                };
                g1.ComputeDiagnostics(client2.Sex);

                // Seed Assessment for Liam (Age 15 - demonstrates Pediatric <18 safeguard)
                var l1 = new Assessment
                {
                    ClientID = client3.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-5),
                    Age = 15,
                    Height = 168.00m,
                    Weight = 58.00m,
                    ActivityLevel = "Moderately Active",
                    SleepHours = 8.5m,
                    WaterIntake = 2.2m
                };
                l1.ComputeDiagnostics(client3.Sex);

                context.Assessments.AddRange(d1, d2, d3, g1, l1);

                // Seed Fitness Goals
                context.FitnessGoals.AddRange(
                    new FitnessGoal
                    {
                        ClientID = client1.ClientID,
                        GoalDescription = "Reach healthy target body weight of 76 kg",
                        TargetValue = 76.00m,
                        CurrentValue = 82.00m,
                        Unit = "kg",
                        TargetDate = DateTime.Today.AddDays(45),
                        Status = "In Progress",
                        DateCreated = DateTime.Now.AddDays(-40)
                    },
                    new FitnessGoal
                    {
                        ClientID = client1.ClientID,
                        GoalDescription = "Walk 8,000 steps per day",
                        TargetValue = 8000m,
                        CurrentValue = 6500m,
                        Unit = "steps",
                        TargetDate = DateTime.Today.AddDays(15),
                        Status = "In Progress",
                        DateCreated = DateTime.Now.AddDays(-15)
                    },
                    new FitnessGoal
                    {
                        ClientID = client2.ClientID,
                        GoalDescription = "Complete 20 weekly strength sessions",
                        TargetValue = 20m,
                        CurrentValue = 20m,
                        Unit = "workouts",
                        TargetDate = DateTime.Today.AddDays(-2),
                        Status = "Completed",
                        DateCreated = DateTime.Now.AddDays(-30)
                    },
                    new FitnessGoal
                    {
                        ClientID = client3.ClientID,
                        GoalDescription = "Maintain 8.5 hours of sleep per night",
                        TargetValue = 8.5m,
                        CurrentValue = 8.5m,
                        Unit = "hours",
                        TargetDate = DateTime.Today.AddDays(30),
                        Status = "In Progress",
                        DateCreated = DateTime.Now.AddDays(-10)
                    }
                );

                context.SaveChanges();
            }

            // 2. Seed Demo Individual User + Linked Profile, Assessments, and Goals
            if (!hasDemoUser)
            {
                var individual = new User
                {
                    FullName = "Alex Phiri",
                    Email = "alex@vitalcheck.com",
                    PasswordHash = demoHash,
                    UserRole = "Individual",
                    DateRegistered = DateTime.Now.AddDays(-30)
                };
                context.Users.Add(individual);
                context.SaveChanges();

                var profile = new ClientProfile
                {
                    UserID = individual.UserID,
                    InstructorID = null,
                    FullName = individual.FullName,
                    Age = 24,
                    Sex = "Male",
                    Height = 175.00m,
                    Weight = 71.50m,
                    DateCreated = DateTime.Now.AddDays(-30)
                };
                context.ClientProfiles.Add(profile);
                context.SaveChanges();

                var a1 = new Assessment
                {
                    ClientID = profile.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-25),
                    Age = 24,
                    Height = 175.00m,
                    Weight = 74.00m,
                    ActivityLevel = "Lightly Active",
                    SleepHours = 6.5m,
                    WaterIntake = 1.9m
                };
                a1.ComputeDiagnostics(profile.Sex);

                var a2 = new Assessment
                {
                    ClientID = profile.ClientID,
                    AssessmentDate = DateTime.Now.AddDays(-4),
                    Age = 24,
                    Height = 175.00m,
                    Weight = 71.50m,
                    ActivityLevel = "Moderately Active",
                    SleepHours = 7.8m,
                    WaterIntake = 2.6m
                };
                a2.ComputeDiagnostics(profile.Sex);

                context.Assessments.AddRange(a1, a2);

                context.FitnessGoals.AddRange(
                    new FitnessGoal
                    {
                        ClientID = profile.ClientID,
                        GoalDescription = "Achieve 70 kg lean fitness target",
                        TargetValue = 70.00m,
                        CurrentValue = 71.50m,
                        Unit = "kg",
                        TargetDate = DateTime.Today.AddDays(30),
                        Status = "In Progress",
                        DateCreated = DateTime.Now.AddDays(-25)
                    },
                    new FitnessGoal
                    {
                        ClientID = profile.ClientID,
                        GoalDescription = "Drink 2.5 L of water daily",
                        TargetValue = 2.5m,
                        CurrentValue = 2.6m,
                        Unit = "L",
                        TargetDate = DateTime.Today.AddDays(10),
                        Status = "Completed",
                        DateCreated = DateTime.Now.AddDays(-20)
                    }
                );

                context.SaveChanges();
            }
        }
    }
}

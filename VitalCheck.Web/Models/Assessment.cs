using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace VitalCheck.Web.Models
{
    /// <summary>
    /// Represents a periodic health & lifestyle diagnostic assessment.
    /// Encapsulates BMI calculation, WHO adult vs pediatric classification,
    /// Mifflin-St Jeor BMR & TDEE, hydration goals, and rule-based wellness feedback.
    /// Maps to the Assessments table in VitalCheckDB.
    /// </summary>
    [Table("Assessments")]
    public class Assessment
    {
        [Key]
        public int AssessmentID { get; set; }

        [Required(ErrorMessage = "Please select a client profile.")]
        [Display(Name = "Client")]
        public int ClientID { get; set; }

        [Display(Name = "Assessment Date")]
        [DataType(DataType.DateTime)]
        public DateTime AssessmentDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Age is required.")]
        [Range(5, 120, ErrorMessage = "Age must be between 5 and 120 years.")]
        public int Age { get; set; }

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

        [Column(TypeName = "decimal(4,1)")]
        [Display(Name = "BMI")]
        public decimal BMI { get; set; }

        [StringLength(50)]
        [Display(Name = "BMI Classification")]
        public string BMICategory { get; set; } = string.Empty;

        [Required(ErrorMessage = "Activity level is required.")]
        [StringLength(50)]
        [Display(Name = "Physical Activity Level")]
        public string ActivityLevel { get; set; } = "Moderately Active";

        [Required(ErrorMessage = "Daily sleep duration is required.")]
        [Range(0, 24, ErrorMessage = "Daily sleep duration must be between 0 and 24 hours.")]
        [Column(TypeName = "decimal(3,1)")]
        [Display(Name = "Sleep (hrs/day)")]
        public decimal SleepHours { get; set; } = 7.5m;

        [Required(ErrorMessage = "Daily water intake is required.")]
        [Range(0, 15, ErrorMessage = "Daily water intake must be between 0 and 15 litres.")]
        [Column(TypeName = "decimal(3,1)")]
        [Display(Name = "Water Intake (L/day)")]
        public decimal WaterIntake { get; set; } = 2.5m;

        [Display(Name = "Wellness Feedback")]
        public string? Feedback { get; set; }

        // Navigation property
        [ForeignKey(nameof(ClientID))]
        public ClientProfile? ClientProfile { get; set; }

        // Allowed activity levels for dropdown lists
        public static readonly string[] ValidActivityLevels =
        {
            "Sedentary",
            "Lightly Active",
            "Moderately Active",
            "Very Active"
        };

        /// <summary>
        /// Calculates Body Mass Index (BMI) = Weight (kg) / [Height (m)]^2.
        /// </summary>
        public static decimal CalculateBMI(decimal weightKg, decimal heightCm)
        {
            if (heightCm <= 0 || weightKg <= 0) return 0m;
            decimal heightM = heightCm / 100.0m;
            decimal bmi = weightKg / (heightM * heightM);
            return Math.Round(bmi, 1);
        }

        /// <summary>
        /// Calculates healthy adult reference weight range based on WHO BMI 18.5 - 24.9.
        /// </summary>
        public static void CalculateIdealWeightRange(decimal heightCm, out decimal minWeightKg, out decimal maxWeightKg)
        {
            if (heightCm <= 0)
            {
                minWeightKg = 0m;
                maxWeightKg = 0m;
                return;
            }

            decimal heightM = heightCm / 100.0m;
            minWeightKg = Math.Round(18.5m * heightM * heightM, 1);
            maxWeightKg = Math.Round(24.9m * heightM * heightM, 1);
        }

        /// <summary>
        /// Calculates Basal Metabolic Rate (BMR) using the Mifflin-St Jeor equation.
        /// </summary>
        public static int CalculateBMR(decimal weightKg, decimal heightCm, int age, string sex)
        {
            if (weightKg <= 0 || heightCm <= 0 || age <= 0) return 0;

            decimal baseBmr = (10m * weightKg) + (6.25m * heightCm) - (5m * age);
            if (string.Equals(sex, "Male", StringComparison.OrdinalIgnoreCase))
                baseBmr += 5m;
            else if (string.Equals(sex, "Female", StringComparison.OrdinalIgnoreCase))
                baseBmr -= 161m;
            else
                baseBmr -= 78m;

            return Math.Max(500, (int)Math.Round(baseBmr));
        }

        /// <summary>
        /// Calculates Total Daily Energy Expenditure (TDEE) using activity multipliers.
        /// </summary>
        public static int CalculateTDEE(int bmr, string activityLevel)
        {
            decimal multiplier = activityLevel switch
            {
                "Sedentary" => 1.2m,
                "Lightly Active" => 1.375m,
                "Moderately Active" => 1.55m,
                "Very Active" => 1.725m,
                _ => 1.4m
            };

            return (int)Math.Round(bmr * multiplier);
        }

        /// <summary>
        /// Calculates daily hydration target (~35 ml per kg, clamped between 1.5 L and 4.5 L).
        /// </summary>
        public static decimal CalculateRecommendedWater(decimal weightKg)
        {
            if (weightKg <= 0) return 2.5m;
            decimal needed = weightKg * 0.035m;
            return Math.Round(Math.Clamp(needed, 1.5m, 4.5m), 1);
        }

        /// <summary>
        /// Determines BMI category while strictly separating minors (&lt; 18) from adult cutoffs.
        /// </summary>
        public static string DetermineBMICategory(decimal bmi, int age)
        {
            if (bmi <= 0) return "N/A";

            if (age < 18)
                return "Pediatric / Adolescent";

            if (bmi < 18.5m) return "Underweight";
            if (bmi < 25.0m) return "Normal weight";
            if (bmi < 30.0m) return "Overweight";
            return "Obese";
        }

        /// <summary>
        /// Populates BMI, BMICategory, and rule-based Feedback for this assessment instance.
        /// </summary>
        public void ComputeDiagnostics(string sex)
        {
            BMI = CalculateBMI(Weight, Height);
            BMICategory = DetermineBMICategory(BMI, Age);
            Feedback = GenerateWellnessFeedback(Age, Height, Weight, sex, BMI, BMICategory, ActivityLevel, SleepHours, WaterIntake);
        }

        /// <summary>
        /// Generates structured rule-based wellness guidance with a non-medical disclaimer.
        /// </summary>
        public static string GenerateWellnessFeedback(int age, decimal heightCm, decimal weightKg, string sex,
                                                      decimal bmi, string bmiCategory, string activityLevel,
                                                      decimal sleepHours, decimal waterIntake)
        {
            var sb = new StringBuilder();

            sb.AppendLine("VITALCHECK WELLNESS & DIAGNOSTIC REPORT");
            sb.AppendLine("Notice: VitalCheck provides general wellness guidance only. It does not replace professional medical diagnosis or advice from a certified healthcare provider.");
            sb.AppendLine();

            sb.AppendLine("1. BODY COMPOSITION & TARGET WEIGHT ANALYSIS");
            if (age < 18)
            {
                sb.AppendLine($"• Subject Age: {age} years. Standard adult BMI cutoffs do not apply to children and teenagers.");
                sb.AppendLine("• Adolescent Guidance: Growth trajectories change rapidly during adolescence. Consult pediatric BMI-for-age percentiles and prioritize whole foods, protein, calcium, and regular active play.");
            }
            else
            {
                CalculateIdealWeightRange(heightCm, out decimal minWeight, out decimal maxWeight);
                sb.AppendLine($"• Calculated BMI: {bmi:F1} ({bmiCategory})");
                sb.AppendLine($"• WHO Healthy Reference Weight for {heightCm:F0} cm: {minWeight:F1} kg – {maxWeight:F1} kg");

                switch (bmiCategory)
                {
                    case "Underweight":
                        decimal toGain = Math.Max(0, minWeight - weightKg);
                        sb.AppendLine($"• Classification: Underweight ({toGain:F1} kg below normal threshold).");
                        sb.AppendLine("• Guidance: Increase nutrient-dense caloric intake (nuts, whole grains, lean protein) and add progressive strength training.");
                        break;
                    case "Normal weight":
                        sb.AppendLine("• Classification: Normal weight. You are within the healthy WHO adult range.");
                        sb.AppendLine("• Guidance: Maintain your balanced nutrition, consistent physical activity, and recovery habits.");
                        break;
                    case "Overweight":
                        decimal toLose = Math.Max(0, weightKg - maxWeight);
                        sb.AppendLine($"• Classification: Overweight ({toLose:F1} kg above normal threshold).");
                        sb.AppendLine("• Guidance: Aim for a moderate deficit (300–500 kcal/day) paired with 150+ minutes/week of cardio and resistance training.");
                        break;
                    case "Obese":
                        decimal toLoseOb = Math.Max(0, weightKg - maxWeight);
                        sb.AppendLine($"• Classification: Obese ({toLoseOb:F1} kg above reference range).");
                        sb.AppendLine("• Guidance: Focus on sustainable milestones (~0.5 kg/week), portion awareness, reduced processed sugars, and consulting a healthcare professional.");
                        break;
                }
            }
            sb.AppendLine();

            int bmr = CalculateBMR(weightKg, heightCm, age, sex);
            int tdee = CalculateTDEE(bmr, activityLevel);
            sb.AppendLine("2. METABOLIC RATE & ENERGY EXPENDITURE (Mifflin-St Jeor)");
            sb.AppendLine($"• Basal Metabolic Rate (BMR): ~{bmr:N0} kcal/day");
            sb.AppendLine($"• Estimated Daily Maintenance (TDEE): ~{tdee:N0} kcal/day ({activityLevel})");
            if (bmi >= 25.0m && age >= 18)
                sb.AppendLine($"• Suggested Weight Loss Target: ~{Math.Max(1200, tdee - 450):N0} kcal/day");
            else if (bmi < 18.5m && age >= 18)
                sb.AppendLine($"• Suggested Weight Gain Target: ~{tdee + 350:N0} kcal/day");
            sb.AppendLine();

            decimal recWater = CalculateRecommendedWater(weightKg);
            sb.AppendLine("3. HYDRATION STATUS");
            sb.AppendLine($"• Reported Intake: {waterIntake:F1} L/day | Personalized Target: {recWater:F1} L/day");
            if (waterIntake < recWater - 0.5m)
                sb.AppendLine("• Deficit Detected: Increase water intake gradually by drinking a glass upon waking and before each meal.");
            else if (waterIntake <= recWater + 1.0m)
                sb.AppendLine("• Optimal Hydration: Your water intake aligns well with your body-weight target.");
            else
                sb.AppendLine("• High Intake: Ensure balanced electrolytes if sustaining high fluid volumes.");
            sb.AppendLine();

            sb.AppendLine("4. SLEEP & CIRCADIAN RECOVERY");
            sb.AppendLine($"• Reported Sleep: {sleepHours:F1} hours/day");
            if (sleepHours < 7.0m)
                sb.AppendLine("• Sleep Debt Detected: Less than 7 hours elevates stress hormones and slows recovery. Reduce screen exposure 45 minutes before bed.");
            else if (sleepHours <= 9.0m)
                sb.AppendLine("• Ideal Duration: 7–9 hours supports optimal muscle recovery, focus, and hormonal balance.");
            else
                sb.AppendLine("• Extended Sleep: Monitor sleep quality and daytime energy levels.");
            sb.AppendLine();

            sb.AppendLine("5. PHYSICAL ACTIVITY ACTION PLAN");
            switch (activityLevel)
            {
                case "Sedentary":
                    sb.AppendLine("• Break up prolonged sitting every hour and start with a daily 20–30 minute brisk walk.");
                    break;
                case "Lightly Active":
                    sb.AppendLine("• Add 2 weekly bodyweight or resistance training sessions to build strength and bone density.");
                    break;
                case "Moderately Active":
                    sb.AppendLine("• Great consistency! Incorporate progressive overload or interval sessions to keep advancing.");
                    break;
                case "Very Active":
                    sb.AppendLine("• Prioritize mobility, planned rest days, and post-workout protein/carbohydrate recovery.");
                    break;
            }

            return sb.ToString();
        }
    }
}

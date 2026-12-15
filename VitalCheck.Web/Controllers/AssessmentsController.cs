using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.Models;

namespace VitalCheck.Web.Controllers
{
    [Authorize]
    public class AssessmentsController : VitalCheckControllerBase
    {
        public AssessmentsController(VitalCheckDbContext db) : base(db)
        {
        }

        // GET: /Assessments
        public async Task<IActionResult> Index(int? clientId)
        {
            var clients = await GetAuthorizedClientsAsync();
            var activeClient = await GetActiveClientAsync(clientId);

            ViewData["Clients"] = clients;
            ViewData["ActiveClient"] = activeClient;

            if (activeClient == null)
            {
                return View(new List<Assessment>());
            }

            var assessments = await Db.Assessments
                .Include(a => a.ClientProfile)
                .Where(a => a.ClientID == activeClient.ClientID)
                .OrderByDescending(a => a.AssessmentDate)
                .ToListAsync();

            return View(assessments);
        }

        // GET: /Assessments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue) return NotFound();

            var assessment = await Db.Assessments
                .Include(a => a.ClientProfile)
                .FirstOrDefaultAsync(a => a.AssessmentID == id.Value);

            if (assessment == null || !await CanAccessClientAsync(assessment.ClientID))
                return NotFound();

            return View(assessment);
        }

        // GET: /Assessments/Create
        public async Task<IActionResult> Create(int? clientId)
        {
            var clients = await GetAuthorizedClientsAsync();
            if (clients.Count == 0)
            {
                TempData["ErrorMessage"] = "Please register a client profile first before running a health assessment.";
                return RedirectToAction("Create", "Clients");
            }

            var activeClient = await GetActiveClientAsync(clientId) ?? clients[0];

            PopulateDropdowns(clients, activeClient.ClientID, "Moderately Active");

            var model = new Assessment
            {
                ClientID = activeClient.ClientID,
                Age = activeClient.Age,
                Height = activeClient.Height,
                Weight = activeClient.Weight,
                ActivityLevel = "Moderately Active",
                SleepHours = 7.5m,
                WaterIntake = Assessment.CalculateRecommendedWater(activeClient.Weight)
            };

            ViewData["ClientSex"] = activeClient.Sex;
            return View(model);
        }

        // POST: /Assessments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ClientID,Age,Height,Weight,ActivityLevel,SleepHours,WaterIntake")] Assessment assessment)
        {
            var clients = await GetAuthorizedClientsAsync();

            if (!await CanAccessClientAsync(assessment.ClientID))
            {
                ModelState.AddModelError(nameof(assessment.ClientID), "Please select a valid client profile.");
            }

            if (!Assessment.ValidActivityLevels.Contains(assessment.ActivityLevel))
            {
                ModelState.AddModelError(nameof(assessment.ActivityLevel), "Please select a valid physical activity level.");
            }

            if (!ModelState.IsValid)
            {
                PopulateDropdowns(clients, assessment.ClientID, assessment.ActivityLevel);
                return View(assessment);
            }

            var client = await Db.ClientProfiles.FindAsync(assessment.ClientID);
            if (client == null) return NotFound();

            try
            {
                assessment.AssessmentDate = DateTime.Now;
                assessment.ComputeDiagnostics(client.Sex);

                Db.Assessments.Add(assessment);

                // Synchronize latest measurements back to ClientProfile
                client.Age = assessment.Age;
                client.Height = assessment.Height;
                client.Weight = assessment.Weight;

                // Synchronize active weight-related FitnessGoals (unit = 'kg')
                var activeWeightGoals = await Db.FitnessGoals
                    .Where(g => g.ClientID == client.ClientID
                             && g.Status == "In Progress"
                             && g.Unit.ToLower() == "kg")
                    .ToListAsync();

                foreach (var goal in activeWeightGoals)
                {
                    goal.CurrentValue = assessment.Weight;
                }

                await Db.SaveChangesAsync();

                HttpContext.Session.SetInt32(ActiveClientSessionKey, client.ClientID);
                TempData["SuccessMessage"] = $"Diagnostic assessment saved! BMI: {assessment.BMI:F1} ({assessment.BMICategory}).";
                return RedirectToAction(nameof(Details), new { id = assessment.AssessmentID });
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to save the assessment to the database. Please try again.");
                PopulateDropdowns(clients, assessment.ClientID, assessment.ActivityLevel);
                return View(assessment);
            }
        }

        // GET: /Assessments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue) return NotFound();

            var assessment = await Db.Assessments
                .Include(a => a.ClientProfile)
                .FirstOrDefaultAsync(a => a.AssessmentID == id.Value);

            if (assessment == null || !await CanAccessClientAsync(assessment.ClientID))
                return NotFound();

            var clients = await GetAuthorizedClientsAsync();
            PopulateDropdowns(clients, assessment.ClientID, assessment.ActivityLevel);
            return View(assessment);
        }

        // POST: /Assessments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("AssessmentID,ClientID,AssessmentDate,Age,Height,Weight,ActivityLevel,SleepHours,WaterIntake")] Assessment input)
        {
            if (id != input.AssessmentID) return NotFound();

            var existing = await Db.Assessments
                .Include(a => a.ClientProfile)
                .FirstOrDefaultAsync(a => a.AssessmentID == id);

            if (existing == null || !await CanAccessClientAsync(existing.ClientID))
                return NotFound();

            if (!Assessment.ValidActivityLevels.Contains(input.ActivityLevel))
            {
                ModelState.AddModelError(nameof(input.ActivityLevel), "Please select a valid physical activity level.");
            }

            if (!ModelState.IsValid)
            {
                var clients = await GetAuthorizedClientsAsync();
                PopulateDropdowns(clients, existing.ClientID, input.ActivityLevel);
                input.ClientProfile = existing.ClientProfile;
                return View(input);
            }

            try
            {
                existing.Age = input.Age;
                existing.Height = input.Height;
                existing.Weight = input.Weight;
                existing.ActivityLevel = input.ActivityLevel;
                existing.SleepHours = input.SleepHours;
                existing.WaterIntake = input.WaterIntake;

                string sex = existing.ClientProfile?.Sex ?? "Male";
                existing.ComputeDiagnostics(sex);

                await Db.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Assessment #{existing.AssessmentID} updated and recalculated (BMI: {existing.BMI:F1}).";
                return RedirectToAction(nameof(Details), new { id = existing.AssessmentID });
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to update the assessment record. Please try again.");
                var clients = await GetAuthorizedClientsAsync();
                PopulateDropdowns(clients, existing.ClientID, input.ActivityLevel);
                return View(input);
            }
        }

        // GET: /Assessments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!id.HasValue) return NotFound();

            var assessment = await Db.Assessments
                .Include(a => a.ClientProfile)
                .FirstOrDefaultAsync(a => a.AssessmentID == id.Value);

            if (assessment == null || !await CanAccessClientAsync(assessment.ClientID))
                return NotFound();

            return View(assessment);
        }

        // POST: /Assessments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var assessment = await Db.Assessments.FindAsync(id);
            if (assessment == null || !await CanAccessClientAsync(assessment.ClientID))
            {
                TempData["ErrorMessage"] = "Assessment record not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                int clientId = assessment.ClientID;
                Db.Assessments.Remove(assessment);
                await Db.SaveChangesAsync();

                TempData["SuccessMessage"] = "Assessment record was deleted successfully.";
                return RedirectToAction(nameof(Index), new { clientId });
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "Unable to delete the assessment record due to a database error.";
                return RedirectToAction(nameof(Index));
            }
        }

        private void PopulateDropdowns(List<ClientProfile> clients, int selectedClientId, string selectedActivity)
        {
            ViewData["ClientList"] = new SelectList(clients, nameof(ClientProfile.ClientID), nameof(ClientProfile.DisplayText), selectedClientId);
            ViewData["ActivityList"] = new SelectList(Assessment.ValidActivityLevels, selectedActivity);
            ViewData["ClientMetaJson"] = System.Text.Json.JsonSerializer.Serialize(
                clients.ToDictionary(
                    c => c.ClientID.ToString(),
                    c => new { c.Age, c.Height, c.Weight, c.Sex, c.FullName }));
        }
    }
}

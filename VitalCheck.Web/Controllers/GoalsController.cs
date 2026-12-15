using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.Models;

namespace VitalCheck.Web.Controllers
{
    [Authorize]
    public class GoalsController : VitalCheckControllerBase
    {
        public GoalsController(VitalCheckDbContext db) : base(db)
        {
        }

        // GET: /Goals
        public async Task<IActionResult> Index(int? clientId, string? status = "All")
        {
            var clients = await GetAuthorizedClientsAsync();
            var activeClient = await GetActiveClientAsync(clientId);

            string currentFilter = string.IsNullOrWhiteSpace(status) ? "All" : status;
            ViewData["Clients"] = clients;
            ViewData["ActiveClient"] = activeClient;
            ViewData["StatusFilter"] = currentFilter;

            if (activeClient == null)
            {
                return View(new List<FitnessGoal>());
            }

            var query = Db.FitnessGoals
                .Include(g => g.ClientProfile)
                .Where(g => g.ClientID == activeClient.ClientID);

            if (!string.Equals(currentFilter, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(g => g.Status == currentFilter);
            }

            var goals = await query
                .OrderBy(g => g.Status == "Completed" ? 1 : 0)
                .ThenBy(g => g.TargetDate)
                .ToListAsync();

            return View(goals);
        }

        // GET: /Goals/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue) return NotFound();

            var goal = await Db.FitnessGoals
                .Include(g => g.ClientProfile)
                .FirstOrDefaultAsync(g => g.GoalID == id.Value);

            if (goal == null || !await CanAccessClientAsync(goal.ClientID))
                return NotFound();

            return View(goal);
        }

        // GET: /Goals/Create
        public async Task<IActionResult> Create(int? clientId)
        {
            var clients = await GetAuthorizedClientsAsync();
            if (clients.Count == 0)
            {
                TempData["ErrorMessage"] = "Please register a client profile first before creating a fitness goal.";
                return RedirectToAction("Create", "Clients");
            }

            var activeClient = await GetActiveClientAsync(clientId) ?? clients[0];
            PopulateDropdowns(clients, activeClient.ClientID, "In Progress");

            var model = new FitnessGoal
            {
                ClientID = activeClient.ClientID,
                CurrentValue = activeClient.Weight,
                TargetValue = Math.Max(40m, activeClient.Weight - 5m),
                Unit = "kg",
                TargetDate = DateTime.Today.AddMonths(1),
                Status = "In Progress"
            };

            return View(model);
        }

        // POST: /Goals/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ClientID,GoalDescription,TargetValue,CurrentValue,Unit,TargetDate,Status")] FitnessGoal goal)
        {
            var clients = await GetAuthorizedClientsAsync();

            if (!await CanAccessClientAsync(goal.ClientID))
            {
                ModelState.AddModelError(nameof(goal.ClientID), "Please select a valid client profile.");
            }

            if (goal.TargetDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(goal.TargetDate), "Target deadline cannot be in the past.");
            }

            if (!FitnessGoal.ValidStatuses.Contains(goal.Status))
            {
                ModelState.AddModelError(nameof(goal.Status), "Please choose a valid status.");
            }

            if (!ModelState.IsValid)
            {
                PopulateDropdowns(clients, goal.ClientID, goal.Status);
                return View(goal);
            }

            string trimmedDescription = goal.GoalDescription.Trim();

            // Prevent duplicate active goal with identical description for the same client
            bool duplicateGoal = await Db.FitnessGoals.AnyAsync(g =>
                g.ClientID == goal.ClientID &&
                g.Status == "In Progress" &&
                g.GoalDescription.ToLower() == trimmedDescription.ToLower());

            if (duplicateGoal)
            {
                ModelState.AddModelError(nameof(goal.GoalDescription),
                    "An active goal with this exact description already exists for this client.");
                PopulateDropdowns(clients, goal.ClientID, goal.Status);
                return View(goal);
            }

            try
            {
                goal.GoalDescription = trimmedDescription;
                goal.Unit = goal.Unit.Trim();
                goal.DateCreated = DateTime.Now;

                Db.FitnessGoals.Add(goal);
                await Db.SaveChangesAsync();

                HttpContext.Session.SetInt32(ActiveClientSessionKey, goal.ClientID);
                TempData["SuccessMessage"] = $"Fitness goal '{goal.GoalDescription}' created successfully.";
                return RedirectToAction(nameof(Index), new { clientId = goal.ClientID });
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to create the fitness goal. Please try again.");
                PopulateDropdowns(clients, goal.ClientID, goal.Status);
                return View(goal);
            }
        }

        // GET: /Goals/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue) return NotFound();

            var goal = await Db.FitnessGoals
                .Include(g => g.ClientProfile)
                .FirstOrDefaultAsync(g => g.GoalID == id.Value);

            if (goal == null || !await CanAccessClientAsync(goal.ClientID))
                return NotFound();

            var clients = await GetAuthorizedClientsAsync();
            PopulateDropdowns(clients, goal.ClientID, goal.Status);
            return View(goal);
        }

        // POST: /Goals/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("GoalID,ClientID,GoalDescription,TargetValue,CurrentValue,Unit,TargetDate,Status")] FitnessGoal input)
        {
            if (id != input.GoalID) return NotFound();

            var existing = await Db.FitnessGoals
                .Include(g => g.ClientProfile)
                .FirstOrDefaultAsync(g => g.GoalID == id);

            if (existing == null || !await CanAccessClientAsync(existing.ClientID))
                return NotFound();

            if (!FitnessGoal.ValidStatuses.Contains(input.Status))
            {
                ModelState.AddModelError(nameof(input.Status), "Please choose a valid status.");
            }

            if (!ModelState.IsValid)
            {
                var clients = await GetAuthorizedClientsAsync();
                PopulateDropdowns(clients, existing.ClientID, input.Status);
                input.ClientProfile = existing.ClientProfile;
                return View(input);
            }

            try
            {
                existing.GoalDescription = input.GoalDescription.Trim();
                existing.TargetValue = input.TargetValue;
                existing.CurrentValue = input.CurrentValue;
                existing.Unit = input.Unit.Trim();
                existing.TargetDate = input.TargetDate.Date;
                existing.Status = input.Status;

                await Db.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Fitness goal '{existing.GoalDescription}' updated successfully.";
                return RedirectToAction(nameof(Index), new { clientId = existing.ClientID });
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to update the fitness goal. Please try again.");
                var clients = await GetAuthorizedClientsAsync();
                PopulateDropdowns(clients, existing.ClientID, input.Status);
                return View(input);
            }
        }

        // POST: /Goals/MarkCompleted/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkCompleted(int id)
        {
            var goal = await Db.FitnessGoals.FindAsync(id);
            if (goal == null || !await CanAccessClientAsync(goal.ClientID))
            {
                TempData["ErrorMessage"] = "Fitness goal not found.";
                return RedirectToAction(nameof(Index));
            }

            goal.Status = "Completed";
            goal.CurrentValue = goal.TargetValue;
            await Db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Goal '{goal.GoalDescription}' marked as Completed!";
            return RedirectToAction(nameof(Index), new { clientId = goal.ClientID });
        }

        // GET: /Goals/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!id.HasValue) return NotFound();

            var goal = await Db.FitnessGoals
                .Include(g => g.ClientProfile)
                .FirstOrDefaultAsync(g => g.GoalID == id.Value);

            if (goal == null || !await CanAccessClientAsync(goal.ClientID))
                return NotFound();

            return View(goal);
        }

        // POST: /Goals/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var goal = await Db.FitnessGoals.FindAsync(id);
            if (goal == null || !await CanAccessClientAsync(goal.ClientID))
            {
                TempData["ErrorMessage"] = "Fitness goal not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                int clientId = goal.ClientID;
                string desc = goal.GoalDescription;
                Db.FitnessGoals.Remove(goal);
                await Db.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Fitness goal '{desc}' deleted successfully.";
                return RedirectToAction(nameof(Index), new { clientId });
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "Unable to delete the fitness goal due to a database error.";
                return RedirectToAction(nameof(Index));
            }
        }

        private void PopulateDropdowns(List<ClientProfile> clients, int selectedClientId, string selectedStatus)
        {
            ViewData["ClientList"] = new SelectList(clients, nameof(ClientProfile.ClientID), nameof(ClientProfile.DisplayText), selectedClientId);
            ViewData["StatusList"] = new SelectList(FitnessGoal.ValidStatuses, selectedStatus);
        }
    }
}

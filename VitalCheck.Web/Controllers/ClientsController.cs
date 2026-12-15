using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.Models;

namespace VitalCheck.Web.Controllers
{
    [Authorize]
    public class ClientsController : VitalCheckControllerBase
    {
        public ClientsController(VitalCheckDbContext db) : base(db)
        {
        }

        // GET: /Clients
        public async Task<IActionResult> Index(string? search)
        {
            ViewData["SearchQuery"] = search ?? string.Empty;

            var clients = await GetAuthorizedClientsAsync();
            var activeClient = await GetActiveClientAsync();
            ViewData["ActiveClientId"] = activeClient?.ClientID;

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                clients = clients
                    .Where(c => c.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                             || c.Sex.Contains(term, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Load assessment & goal counts per client for table display
            var clientIds = clients.Select(c => c.ClientID).ToList();
            var assessmentCounts = await Db.Assessments
                .Where(a => clientIds.Contains(a.ClientID))
                .GroupBy(a => a.ClientID)
                .Select(g => new { ClientID = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.ClientID, x => x.Count);

            var activeGoalCounts = await Db.FitnessGoals
                .Where(g => clientIds.Contains(g.ClientID) && g.Status == "In Progress")
                .GroupBy(g => g.ClientID)
                .Select(g => new { ClientID = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.ClientID, x => x.Count);

            ViewData["AssessmentCounts"] = assessmentCounts;
            ViewData["ActiveGoalCounts"] = activeGoalCounts;

            return View(clients);
        }

        // GET: /Clients/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue) return NotFound();
            if (!await CanAccessClientAsync(id.Value)) return NotFound();

            var client = await Db.ClientProfiles
                .Include(c => c.Assessments.OrderByDescending(a => a.AssessmentDate).Take(5))
                .Include(c => c.FitnessGoals.OrderBy(g => g.TargetDate))
                .FirstOrDefaultAsync(c => c.ClientID == id.Value);

            if (client == null) return NotFound();

            return View(client);
        }

        // GET: /Clients/Create
        public IActionResult Create()
        {
            if (IsIndividual)
            {
                TempData["ErrorMessage"] = "Individual accounts have a single linked profile. Use Edit to update your details.";
                return RedirectToAction(nameof(Index));
            }

            return View(new ClientProfile { Age = 28, Sex = "Male", Height = 172m, Weight = 70m });
        }

        // POST: /Clients/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FullName,Age,Sex,Height,Weight")] ClientProfile client)
        {
            if (IsIndividual || !CurrentUserId.HasValue)
            {
                TempData["ErrorMessage"] = "Only Fitness Instructors can register additional client profiles.";
                return RedirectToAction(nameof(Index));
            }

            if (client.Sex != "Male" && client.Sex != "Female" && client.Sex != "Other")
            {
                ModelState.AddModelError(nameof(client.Sex), "Sex must be Male, Female, or Other.");
            }

            if (!ModelState.IsValid)
            {
                return View(client);
            }

            string normalizedName = client.FullName.Trim();

            // Prevent accidental duplicate client profile with identical name & age under same instructor
            bool duplicateExists = await Db.ClientProfiles.AnyAsync(c =>
                c.InstructorID == CurrentUserId.Value &&
                c.FullName.ToLower() == normalizedName.ToLower() &&
                c.Age == client.Age);

            if (duplicateExists)
            {
                ModelState.AddModelError(nameof(client.FullName),
                    $"A client named '{normalizedName}' (Age {client.Age}) is already registered under your account.");
                return View(client);
            }

            try
            {
                client.FullName = normalizedName;
                client.InstructorID = CurrentUserId.Value;
                client.UserID = null;
                client.DateCreated = DateTime.Now;

                Db.ClientProfiles.Add(client);
                await Db.SaveChangesAsync();

                // Set newly created client as active context for convenience
                HttpContext.Session.SetInt32(ActiveClientSessionKey, client.ClientID);
                TempData["SuccessMessage"] = $"Client profile '{client.FullName}' was created and set as your active client.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to save client profile to the database. Please try again.");
                return View(client);
            }
        }

        // GET: /Clients/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue) return NotFound();
            if (!await CanAccessClientAsync(id.Value)) return NotFound();

            var client = await Db.ClientProfiles.FindAsync(id.Value);
            if (client == null) return NotFound();

            return View(client);
        }

        // POST: /Clients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ClientID,FullName,Age,Sex,Height,Weight")] ClientProfile input)
        {
            if (id != input.ClientID) return NotFound();
            if (!await CanAccessClientAsync(id)) return NotFound();

            if (input.Sex != "Male" && input.Sex != "Female" && input.Sex != "Other")
            {
                ModelState.AddModelError(nameof(input.Sex), "Sex must be Male, Female, or Other.");
            }

            if (!ModelState.IsValid)
            {
                return View(input);
            }

            var existing = await Db.ClientProfiles.FindAsync(id);
            if (existing == null) return NotFound();

            try
            {
                existing.FullName = input.FullName.Trim();
                existing.Age = input.Age;
                existing.Sex = input.Sex;
                existing.Height = input.Height;
                existing.Weight = input.Weight;

                await Db.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Profile for '{existing.FullName}' updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Unable to update the client profile. Please try again.");
                return View(input);
            }
        }

        // GET: /Clients/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!id.HasValue) return NotFound();
            if (!await CanAccessClientAsync(id.Value)) return NotFound();

            if (IsIndividual)
            {
                TempData["ErrorMessage"] = "You cannot delete your primary personal profile while signed in as an Individual.";
                return RedirectToAction(nameof(Index));
            }

            var client = await Db.ClientProfiles
                .Include(c => c.Assessments)
                .Include(c => c.FitnessGoals)
                .FirstOrDefaultAsync(c => c.ClientID == id.Value);

            if (client == null) return NotFound();

            return View(client);
        }

        // POST: /Clients/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await CanAccessClientAsync(id)) return NotFound();

            if (IsIndividual)
            {
                TempData["ErrorMessage"] = "You cannot delete your primary personal profile.";
                return RedirectToAction(nameof(Index));
            }

            var client = await Db.ClientProfiles.FindAsync(id);
            if (client == null)
            {
                TempData["ErrorMessage"] = "Client profile was not found or was already deleted.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                string deletedName = client.FullName;
                Db.ClientProfiles.Remove(client);
                await Db.SaveChangesAsync();

                if (HttpContext.Session.GetInt32(ActiveClientSessionKey) == id)
                {
                    HttpContext.Session.Remove(ActiveClientSessionKey);
                }

                TempData["SuccessMessage"] = $"Client '{deletedName}' and all associated assessments and goals were deleted.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "Could not delete the client record due to a database error.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Clients/SelectActive/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectActive(int id, string? returnUrl = null)
        {
            if (!await CanAccessClientAsync(id))
            {
                TempData["ErrorMessage"] = "Selected client was not found.";
                return RedirectToAction(nameof(Index));
            }

            var client = await Db.ClientProfiles.FindAsync(id);
            if (client != null)
            {
                HttpContext.Session.SetInt32(ActiveClientSessionKey, client.ClientID);
                TempData["SuccessMessage"] = $"Active client switched to '{client.FullName}'.";
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}

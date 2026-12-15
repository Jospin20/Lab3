using System.Diagnostics;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.Models;
using VitalCheck.Web.ViewModels;

namespace VitalCheck.Web.Controllers
{
    public class HomeController : VitalCheckControllerBase
    {
        public HomeController(VitalCheckDbContext db) : base(db)
        {
        }

        public async Task<IActionResult> Index(int? clientId)
        {
            if (User.Identity?.IsAuthenticated != true || !CurrentUserId.HasValue)
            {
                // Provide aggregate platform counters for the public landing showcase
                var publicVm = new DashboardViewModel
                {
                    IsAuthenticated = false,
                    TotalClientsCount = await Db.ClientProfiles.CountAsync(),
                    TotalAssessmentsCount = await Db.Assessments.CountAsync(),
                    ActiveGoalsCount = await Db.FitnessGoals.CountAsync(g => g.Status == "In Progress"),
                    CompletedGoalsCount = await Db.FitnessGoals.CountAsync(g => g.Status == "Completed")
                };
                return View(publicVm);
            }

            var currentUser = await Db.Users.FindAsync(CurrentUserId.Value);
            if (currentUser == null)
            {
                // Stale auth cookie after DB reset — sign out cleanly
                HttpContext.Session.Clear();
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login", "Account");
            }

            var clients = await GetAuthorizedClientsAsync();
            var activeClient = await GetActiveClientAsync(clientId);

            var vm = new DashboardViewModel
            {
                IsAuthenticated = true,
                CurrentUser = currentUser,
                ActiveClient = activeClient,
                ManagedClients = clients,
                TotalClientsCount = clients.Count
            };

            if (activeClient != null)
            {
                vm.RecentAssessments = await Db.Assessments
                    .Where(a => a.ClientID == activeClient.ClientID)
                    .OrderByDescending(a => a.AssessmentDate)
                    .Take(5)
                    .ToListAsync();

                vm.LatestAssessment = vm.RecentAssessments.FirstOrDefault();

                vm.TotalAssessmentsCount = await Db.Assessments
                    .CountAsync(a => a.ClientID == activeClient.ClientID);

                vm.ActiveGoals = await Db.FitnessGoals
                    .Where(g => g.ClientID == activeClient.ClientID && g.Status == "In Progress")
                    .OrderBy(g => g.TargetDate)
                    .Take(5)
                    .ToListAsync();

                vm.ActiveGoalsCount = await Db.FitnessGoals
                    .CountAsync(g => g.ClientID == activeClient.ClientID && g.Status == "In Progress");

                vm.CompletedGoalsCount = await Db.FitnessGoals
                    .CountAsync(g => g.ClientID == activeClient.ClientID && g.Status == "Completed");
            }

            return View(vm);
        }

        public async Task<IActionResult> About()
        {
            bool dbConnected = false;
            int usersCount = 0, clientsCount = 0, assessmentsCount = 0, goalsCount = 0;

            try
            {
                dbConnected = await Db.Database.CanConnectAsync();
                if (dbConnected)
                {
                    usersCount = await Db.Users.CountAsync();
                    clientsCount = await Db.ClientProfiles.CountAsync();
                    assessmentsCount = await Db.Assessments.CountAsync();
                    goalsCount = await Db.FitnessGoals.CountAsync();
                }
            }
            catch
            {
                dbConnected = false;
            }

            ViewData["DbConnected"] = dbConnected;
            ViewData["UsersCount"] = usersCount;
            ViewData["ClientsCount"] = clientsCount;
            ViewData["AssessmentsCount"] = assessmentsCount;
            ViewData["GoalsCount"] = goalsCount;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

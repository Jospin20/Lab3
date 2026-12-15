using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.ViewModels;

namespace VitalCheck.Web.Controllers
{
    [Authorize]
    public class ProgressController : VitalCheckControllerBase
    {
        public ProgressController(VitalCheckDbContext db) : base(db)
        {
        }

        // GET: /Progress
        public async Task<IActionResult> Index(int? clientId, int? assessmentId)
        {
            var clients = await GetAuthorizedClientsAsync();
            var activeClient = await GetActiveClientAsync(clientId);

            var vm = new ProgressViewModel
            {
                ActiveClient = activeClient,
                AvailableClients = clients
            };

            if (activeClient != null)
            {
                vm.Assessments = await Db.Assessments
                    .Where(a => a.ClientID == activeClient.ClientID)
                    .OrderByDescending(a => a.AssessmentDate)
                    .ToListAsync();

                vm.SelectedAssessment = assessmentId.HasValue
                    ? vm.Assessments.FirstOrDefault(a => a.AssessmentID == assessmentId.Value) ?? vm.Assessments.FirstOrDefault()
                    : vm.Assessments.FirstOrDefault();
            }

            return View(vm);
        }
    }
}

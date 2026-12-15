using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitalCheck.Web.Data;
using VitalCheck.Web.Models;

namespace VitalCheck.Web.Controllers
{
    /// <summary>
    /// Shared base controller providing user identity helpers, ownership authorization,
    /// and Instructor active-client session context.
    /// </summary>
    public abstract class VitalCheckControllerBase : Controller
    {
        protected const string ActiveClientSessionKey = "ActiveClientId";
        protected readonly VitalCheckDbContext Db;

        protected VitalCheckControllerBase(VitalCheckDbContext db)
        {
            Db = db;
        }

        protected int? CurrentUserId
        {
            get
            {
                string? idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(idClaim, out int id) ? id : null;
            }
        }

        protected string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role) ?? "Individual";
        protected bool IsInstructor => string.Equals(CurrentUserRole, "Instructor", StringComparison.OrdinalIgnoreCase);
        protected bool IsIndividual => !IsInstructor;

        protected async Task<List<ClientProfile>> GetAuthorizedClientsAsync()
        {
            if (!CurrentUserId.HasValue) return new List<ClientProfile>();

            int userId = CurrentUserId.Value;

            if (IsInstructor)
            {
                return await Db.ClientProfiles
                    .Where(c => c.InstructorID == userId)
                    .OrderBy(c => c.FullName)
                    .ToListAsync();
            }

            return await Db.ClientProfiles
                .Where(c => c.UserID == userId)
                .OrderBy(c => c.ClientID)
                .ToListAsync();
        }

        protected async Task<ClientProfile?> GetActiveClientAsync(int? requestedClientId = null)
        {
            var clients = await GetAuthorizedClientsAsync();
            if (clients.Count == 0) return null;

            if (requestedClientId.HasValue)
            {
                var requested = clients.FirstOrDefault(c => c.ClientID == requestedClientId.Value);
                if (requested != null)
                {
                    HttpContext.Session.SetInt32(ActiveClientSessionKey, requested.ClientID);
                    return requested;
                }
            }

            int? sessionClientId = HttpContext.Session.GetInt32(ActiveClientSessionKey);
            if (sessionClientId.HasValue)
            {
                var fromSession = clients.FirstOrDefault(c => c.ClientID == sessionClientId.Value);
                if (fromSession != null) return fromSession;
            }

            var first = clients[0];
            HttpContext.Session.SetInt32(ActiveClientSessionKey, first.ClientID);
            return first;
        }

        protected async Task<bool> CanAccessClientAsync(int clientId)
        {
            if (!CurrentUserId.HasValue) return false;
            int userId = CurrentUserId.Value;

            if (IsInstructor)
                return await Db.ClientProfiles.AnyAsync(c => c.ClientID == clientId && c.InstructorID == userId);

            return await Db.ClientProfiles.AnyAsync(c => c.ClientID == clientId && c.UserID == userId);
        }
    }
}

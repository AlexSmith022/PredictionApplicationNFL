using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers
{
    /// <summary>Lets administrators review accounts and manage regular users.</summary>
    /// <param name="users">The Identity manager for account lookup and changes.</param>
    /// <param name="context">The database context used to load role assignments for the account list.</param>
    [Authorize(Roles = ApplicationRoles.Admin)]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    [Route("Admin/Users")]
    public sealed class AdminUsersController(UserManager<IdentityUser> users, ApplicationDbContext context) : Controller
    {
        /// <summary>Lists registered accounts with their assigned roles.</summary>
        /// <param name="cancellationToken">The cancellation token for the account and role queries.</param>
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var accounts = await users.Users
                .OrderBy(user => user.Email)
                .ThenBy(user => user.Id)
                .Select(user => new { user.Id, Email = user.Email ?? user.UserName ?? string.Empty })
                .ToListAsync(cancellationToken);

            var assignments = await (
                from membership in context.UserRoles
                join role in context.Roles on membership.RoleId equals role.Id
                where role.Name != null
                orderby role.Name
                select new { membership.UserId, Role = role.Name! })
                .ToListAsync(cancellationToken);

            var rolesByUser = assignments.ToLookup(assignment => assignment.UserId, assignment => assignment.Role);
            var summaries = accounts.Select(account =>
                Summarize(account.Id, account.Email, rolesByUser[account.Id].ToArray())).ToList();

            return View(summaries);
        }

        /// <summary>Displays one account and its roles.</summary>
        /// <param name="id">The Identity account ID.</param>
        [HttpGet("{id}")]
        public async Task<IActionResult> Details(string id)
        {
            var user = await users.FindByIdAsync(id);
            return user == null ? NotFound() : View(await LoadSummaryAsync(user));
        }

        /// <summary>Displays the current email address for an editable account.</summary>
        /// <param name="id">The Identity account ID.</param>
        [HttpGet("{id}/edit")]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await users.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            if (await IsProtectedAsync(user))
            {
                return Forbid();
            }

            ViewData["UserId"] = user.Id;
            return View(new EditUserEmailViewModel { Email = user.Email ?? user.UserName ?? string.Empty });
        }

        /// <summary>Updates the account's email and sign-in username together.</summary>
        /// <param name="id">The Identity account ID from the route.</param>
        /// <param name="model">The submitted email address.</param>
        [HttpPost("{id}/edit")]
        public async Task<IActionResult> Edit([FromRoute] string id, EditUserEmailViewModel model)
        {
            var user = await users.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            if (await IsProtectedAsync(user))
            {
                return Forbid();
            }

            ViewData["UserId"] = user.Id;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            if (user.Email == email && user.UserName == email)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            user.Email = email;
            user.UserName = email;
            user.EmailConfirmed = false;

            try
            {
                // Identity validates and saves both sign-in fields with the new security stamp.
                var result = await users.UpdateSecurityStampAsync(user);
                if (result.Succeeded)
                {
                    TempData["UserResult"] = "User updated.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                foreach (var error in result.Errors)
                {
                    var field = error.Code is "DuplicateEmail" or "DuplicateUserName" or "InvalidEmail" or "InvalidUserName"
                        ? nameof(model.Email)
                        : string.Empty;
                    ModelState.AddModelError(field, error.Description);
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UserNameIndex" })
            {
                ModelState.AddModelError(nameof(model.Email), "An account already exists for this email address.");
            }

            return View(model);
        }

        /// <summary>Confirms the account and related records that will be removed.</summary>
        /// <param name="id">The Identity account ID.</param>
        [HttpGet("{id}/delete")]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await users.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var account = await LoadSummaryAsync(user);
            return account.CanManage ? View(account) : Forbid();
        }

        /// <summary>Deletes the confirmed regular account through Identity.</summary>
        /// <param name="id">The Identity account ID from the route.</param>
        [HttpPost("{id}/delete"), ActionName(nameof(Delete))]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] string id)
        {
            var user = await users.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            if (await IsProtectedAsync(user))
            {
                return Forbid();
            }

            var result = await users.DeleteAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(nameof(Delete), await LoadSummaryAsync(user));
            }

            TempData["UserResult"] = "User deleted.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Loads the safe display fields and role names for one account.</summary>
        /// <param name="user">The account to display.</param>
        private async Task<AdminUserSummary> LoadSummaryAsync(IdentityUser user) =>
            Summarize(user.Id, user.Email ?? user.UserName ?? string.Empty, (await users.GetRolesAsync(user)).ToArray());

        /// <summary>Builds a display model with the available actions for the account.</summary>
        /// <param name="id">The Identity account ID.</param>
        /// <param name="email">The account's sign-in email.</param>
        /// <param name="roles">The account's assigned roles.</param>
        private AdminUserSummary Summarize(string id, string email, IReadOnlyList<string> roles) =>
            new(id, email, roles, id != users.GetUserId(User) && !roles.Contains(ApplicationRoles.Admin, StringComparer.OrdinalIgnoreCase));

        /// <summary>Checks whether the account is the current administrator or another administrator.</summary>
        /// <param name="user">The account targeted by an edit or delete request.</param>
        private async Task<bool> IsProtectedAsync(IdentityUser user) =>
            user.Id == users.GetUserId(User) || await users.IsInRoleAsync(user, ApplicationRoles.Admin);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers
{
    /// <summary>Handles registration, sign-in, sign-out, and the signed-in account page.</summary>
    [Authorize]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _users;
        private readonly SignInManager<IdentityUser> _signIn;
        private readonly ApplicationDbContext _context;

        /// <summary>Receives the Identity managers and their shared database context.</summary>
        /// <param name="users">The manager for creating users and assigning roles.</param>
        /// <param name="signIn">The manager for validating credentials and managing sessions.</param>
        /// <param name="context">The context used to commit account creation and role assignment together.</param>
        public AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn,
            ApplicationDbContext context)
        {
            _users = users;
            _signIn = signIn;
            _context = context;
        }

        /// <summary>Displays the signed-in account identifier.</summary>
        /// <returns>The account page.</returns>
        [HttpGet]
        public IActionResult Index() => View();

        /// <summary>Displays the registration form.</summary>
        /// <returns>A blank registration form or the current account page.</returns>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register() => User.Identity?.IsAuthenticated == true
            ? RedirectToAction(nameof(Index))
            : View();

        /// <summary>Validates and creates a standard account, then signs the user in.</summary>
        /// <param name="model">The submitted email, password, and password confirmation.</param>
        /// <returns>The home page redirect or the form with validation errors.</returns>
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new IdentityUser { UserName = model.Email, Email = model.Email };
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var result = await _users.CreateAsync(user, model.Password);
                if (!result.Succeeded)
                {
                    if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
                    {
                        ModelState.AddModelError(nameof(model.Email), "An account already exists for this email address.");
                    }

                    foreach (var error in result.Errors)
                    {
                        if (error.Code is "InvalidEmail" or "InvalidUserName")
                        {
                            ModelState.AddModelError(nameof(model.Email), "Enter a supported email address.");
                        }
                        else if (error.Code.StartsWith("Password", StringComparison.Ordinal))
                        {
                            ModelState.AddModelError(nameof(model.Password), error.Description);
                        }
                    }

                    if (ModelState.IsValid)
                    {
                        ModelState.AddModelError(string.Empty, "Registration is temporarily unavailable. Please try again.");
                    }

                    return View(model);
                }

                // A failed role assignment rolls back the new account as well.
                var roleResult = await _users.AddToRoleAsync(user, ApplicationRoles.User);
                if (!roleResult.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, "Registration is temporarily unavailable. Please try again.");
                    return View(model);
                }

                await transaction.CommitAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UserNameIndex" })
            {
                // The unique normalized username also catches simultaneous sign-ups with the same email.
                ModelState.AddModelError(nameof(model.Email), "An account already exists for this email address.");
                return View(model);
            }

            await _signIn.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        /// <summary>Displays the sign-in form with a local destination, if supplied.</summary>
        /// <param name="returnUrl">The originally requested page.</param>
        /// <returns>The sign-in form or a redirect for an already signed-in user.</returns>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectAfterLogin(returnUrl);
            }

            return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
        }

        /// <summary>Validates credentials with Identity and counts failures toward account lockout.</summary>
        /// <param name="model">The credentials, cookie preference, and requested destination.</param>
        /// <returns>A local redirect on success or the login form with an error.</returns>
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectAfterLogin(model.ReturnUrl);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signIn.PasswordSignInAsync(model.Email, model.Password,
                model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                return RedirectAfterLogin(model.ReturnUrl);
            }

            ModelState.AddModelError(string.Empty,
                "Sign-in failed. Check your email and password. If you have tried several times, wait 15 minutes before trying again.");
            return View(model);
        }

        /// <summary>Clears the Identity session cookie for the current browser.</summary>
        /// <returns>A redirect to the home page.</returns>
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        /// <summary>Displays an explanation for signed-in users denied access by a role requirement.</summary>
        /// <returns>An access-denied page with HTTP status 403.</returns>
        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        /// <summary>Redirects only to a local URL after sign-in.</summary>
        /// <param name="returnUrl">The untrusted requested destination.</param>
        /// <returns>A redirect to the validated local page or the home page.</returns>
        private IActionResult RedirectAfterLogin(string? returnUrl) => Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace NFLPredictions.Data
{
    /// <summary>Creates the application's Identity roles and optional first administrator.</summary>
    public static class IdentityInitializer
    {
        /// <summary>Seeds roles and provisions the configured administrator before serving requests.</summary>
        /// <param name="services">The application's service provider.</param>
        /// <param name="configuration">Configuration supplying optional administrator credentials.</param>
        /// <returns>A task that completes when all Identity changes are committed.</returns>
        public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
        {
            var email = configuration["Admin:Email"]?.Trim();
            var password = configuration["Admin:Password"];
            if (string.IsNullOrWhiteSpace(email) != string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Set both Admin:Email and Admin:Password to provision an administrator.");
            }

            await using var scope = services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            await using var transaction = await context.Database.BeginTransactionAsync();
            // Serialize Identity initialization across app instances using this PostgreSQL database.
            await context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1877642103, 1)");

            foreach (var role in new[] { ApplicationRoles.User, ApplicationRoles.Admin })
            {
                if (!await roles.RoleExistsAsync(role))
                {
                    EnsureSuccess(await roles.CreateAsync(new IdentityRole(role)), "creating an application role");
                }
            }

            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
            {
                var administrator = await users.FindByEmailAsync(email);
                if (administrator == null)
                {
                    if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email) || password.Length > 128)
                    {
                        throw new InvalidOperationException("The administrator email or password does not meet the application's account requirements.");
                    }

                    administrator = new IdentityUser { UserName = email, Email = email };
                    EnsureSuccess(await users.CreateAsync(administrator, password), "creating the administrator");
                    EnsureSuccess(await users.AddToRolesAsync(administrator,
                        new[] { ApplicationRoles.User, ApplicationRoles.Admin }), "assigning administrator roles");
                }
                else if (!await users.IsInRoleAsync(administrator, ApplicationRoles.Admin))
                {
                    // Public registration does not prove ownership of the submitted email address.
                    throw new InvalidOperationException("The configured administrator email belongs to a standard account. Use an unused email address.");
                }
            }

            await transaction.CommitAsync();
        }

        /// <summary>Reports failed Identity setup without including credential values.</summary>
        /// <param name="result">The result of the Identity operation.</param>
        /// <param name="operation">A description of the operation for startup diagnostics.</param>
        private static void EnsureSuccess(IdentityResult result, string operation)
        {
            if (!result.Succeeded)
            {
                var errorCodes = string.Join(", ", result.Errors.Select(error => error.Code));
                throw new InvalidOperationException($"Identity initialization failed while {operation}. Error codes: {errorCodes}.");
            }
        }
    }
}

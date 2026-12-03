using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Displays an account and its role assignments in Admin Tools.</summary>
    /// <param name="Id">The Identity account ID.</param>
    /// <param name="Email">The account's sign-in email.</param>
    /// <param name="Roles">The account's assigned roles.</param>
    /// <param name="CanManage">Whether Admin Tools permits changes to this account.</param>
    public sealed record AdminUserSummary(string Id, string Email, IReadOnlyList<string> Roles, bool CanManage);

    /// <summary>Contains the sign-in email an administrator can update.</summary>
    public sealed class EditUserEmailViewModel
    {
        /// <summary>The user's new sign-in email address.</summary>
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}

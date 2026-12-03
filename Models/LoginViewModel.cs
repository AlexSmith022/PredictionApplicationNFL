using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Contains credentials, session preference, and the optional post-login destination.</summary>
    public class LoginViewModel
    {
        /// <summary>The email used to sign in to the account.</summary>
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>The submitted account password.</summary>
        [Required, StringLength(128), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        /// <summary>Whether to persist the session across browser restarts.</summary>
        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }

        /// <summary>The requested destination, checked for a local URL before redirecting.</summary>
        public string? ReturnUrl { get; set; }
    }
}

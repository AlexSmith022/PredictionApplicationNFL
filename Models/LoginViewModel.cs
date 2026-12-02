using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Contains credentials, session preference, and the optional post-login destination.</summary>
    public class LoginViewModel
    {
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(128), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}

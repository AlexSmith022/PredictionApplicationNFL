using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Contains the fields visitors can submit when creating an account.</summary>
    public class RegisterViewModel
    {
        /// <summary>The email used to sign in to the account.</summary>
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>The submitted account password.</summary>
        [Required, StringLength(128, MinimumLength = 12), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        /// <summary>The retyped password used to catch typing mistakes.</summary>
        [Required, DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

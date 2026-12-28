using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.ViewModels;

public sealed class LoginViewModel
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(128)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}

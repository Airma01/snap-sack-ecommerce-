using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public sealed class RefreshToken
{
    [Key] public int RefreshTokenId { get; set; }
    public int UserId { get; set; }
    public ApplicationUser? User { get; set; }
    [Required, StringLength(64)] public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    [StringLength(64)] public string? ReplacedByTokenHash { get; set; }
}

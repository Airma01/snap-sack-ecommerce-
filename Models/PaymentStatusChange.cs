using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class PaymentStatusChange
{
    [Key]
    public int PaymentStatusChangeId { get; set; }
    public int PaymentId { get; set; }
    public Payment? Payment { get; set; }
    [Required]
    public string PreviousStatus { get; set; } = string.Empty;
    [Required]
    public string NewStatus { get; set; } = string.Empty;
    public int ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    [Required, StringLength(500)]
    public string Note { get; set; } = string.Empty;
}

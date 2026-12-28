using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class CategoryFormViewModel
{
    public int CategoryId { get; set; }
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;
}

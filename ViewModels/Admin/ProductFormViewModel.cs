using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class ProductFormViewModel
{
    public int ProductId { get; set; }

    [Required, StringLength(160, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")]
    public int CategoryId { get; set; }

    public bool IsAvailable { get; set; } = true;
    public IFormFile? ImageUpload { get; set; }
    public string? CurrentImageUrl { get; set; }
    public IReadOnlyList<SelectListItem> Categories { get; set; } = [];
}

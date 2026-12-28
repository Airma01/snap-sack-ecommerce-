using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.ViewModels;

public sealed class StorefrontHomeViewModel
{
    public IReadOnlyList<StoreCategoryCard> Categories { get; init; } = [];
    public IReadOnlyList<StoreProductCard> FeaturedProducts { get; init; } = [];
    public IReadOnlyList<StoreProductCard> NewArrivals { get; init; } = [];
    public IReadOnlyList<StoreProductCard> BestSellers { get; init; } = [];
    public IReadOnlyList<HomeReviewCard> CustomerReviews { get; init; } = [];
}

public sealed record StoreCategoryCard(int CategoryId, string Name, string Description, int ProductCount);
public sealed record HomeReviewCard(string CustomerName, string ProductName, int Rating, string Comment, DateTime CreatedAt);
public sealed record StoreProductCard(int ProductId, int CategoryId, string Name, string Description, decimal Price, string? ImageUrl, string CategoryName,
    int StockQuantity, double AverageRating, int ReviewCount, bool IsAvailable);

public sealed class ProductCatalogViewModel
{
    public IReadOnlyList<StoreProductCard> Products { get; init; } = [];
    public IReadOnlyList<CategoryOptionViewModel> Categories { get; init; } = [];
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public decimal? MinimumPrice { get; init; }
    public decimal? MaximumPrice { get; init; }
    public string Sort { get; init; } = "newest";
    public int Page { get; init; }
    public int PageCount { get; init; }
    public int TotalCount { get; init; }
}

public sealed record CategoryOptionViewModel(int CategoryId, string Name);

public sealed class StoreCategoryViewModel
{
    public IReadOnlyList<StoreCategoryCard> Categories { get; init; } = [];
}

public sealed class ProductDetailsPageViewModel
{
    public required StoreProductCard Product { get; init; }
    public IReadOnlyList<StoreProductCard> RelatedProducts { get; init; } = [];
    public IReadOnlyList<PublicReviewViewModel> Reviews { get; init; } = [];
    public bool CanReview { get; init; }
    public bool HasReviewed { get; init; }
}

public sealed record PublicReviewViewModel(int ReviewId, string CustomerName, int Rating, string Comment, DateTime CreatedAt);

public sealed class WishlistPageViewModel
{
    public IReadOnlyList<WishlistProductRowViewModel> Products { get; init; } = [];
}

public sealed record WishlistProductRowViewModel(int WishlistItemId, StoreProductCard Product);

public sealed class CartPageViewModel
{
    public IReadOnlyList<CartLineViewModel> Lines { get; init; } = [];
    public decimal Total { get; init; }
}

public sealed record CartLineViewModel(int CartItemId, int ProductId, string Name, string? ImageUrl,
    decimal UnitPrice, int Quantity, int StockQuantity, bool IsAvailable)
{
    public decimal Subtotal => UnitPrice * Quantity;
}

public sealed class CartQuantityViewModel
{
    [Range(1, 100)]
    public int Quantity { get; set; }
}

public sealed class CheckoutViewModel : IValidatableObject
{
    public int? AddressId { get; set; }
    public bool AddNewAddress { get; set; }
    [StringLength(100)] public string City { get; set; } = string.Empty;
    [StringLength(100)] public string SubCity { get; set; } = string.Empty;
    [StringLength(300)] public string SpecificAddress { get; set; } = string.Empty;
    [Phone, StringLength(32)] public string PhoneNumber { get; set; } = string.Empty;
    [Required]
    public string PaymentMethod { get; set; } = "Cash on Delivery";
    public IReadOnlyList<AddressRowViewModel> Addresses { get; set; } = [];
    public IReadOnlyList<CartLineViewModel> Lines { get; set; } = [];
    public decimal Total { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AddNewAddress)
        {
            if (string.IsNullOrWhiteSpace(City)) yield return new ValidationResult("Enter a city.", [nameof(City)]);
            if (string.IsNullOrWhiteSpace(SubCity)) yield return new ValidationResult("Enter a sub-city.", [nameof(SubCity)]);
            if (string.IsNullOrWhiteSpace(SpecificAddress)) yield return new ValidationResult("Enter the specific address.", [nameof(SpecificAddress)]);
            if (string.IsNullOrWhiteSpace(PhoneNumber)) yield return new ValidationResult("Enter a delivery phone number.", [nameof(PhoneNumber)]);
        }
        else if (!AddressId.HasValue)
        {
            yield return new ValidationResult("Select a saved address or enter a new one.", [nameof(AddressId)]);
        }

        if (PaymentMethod is not ("Cash on Delivery" or "Bank Transfer"))
            yield return new ValidationResult("Choose a supported payment method.", [nameof(PaymentMethod)]);
    }
}

public sealed record AddressRowViewModel(int AddressId, string City, string SubCity, string SpecificAddress,
    string PhoneNumber, bool IsDefault);

public sealed class AddressFormViewModel
{
    public int? AddressId { get; set; }
    [Required, StringLength(100)] public string City { get; set; } = string.Empty;
    [Required, StringLength(100)] public string SubCity { get; set; } = string.Empty;
    [Required, StringLength(300)] public string SpecificAddress { get; set; } = string.Empty;
    [Required, Phone, StringLength(32)] public string PhoneNumber { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public sealed class CustomerDashboardViewModel
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required string PhoneNumber { get; init; }
    public int OrderCount { get; init; }
    public int WishlistCount { get; init; }
    public int CartCount { get; init; }
    public IReadOnlyList<CustomerOrderRowViewModel> RecentOrders { get; init; } = [];
    public IReadOnlyList<CustomerReviewCandidateViewModel> ReviewableProducts { get; init; } = [];
}

public sealed record CustomerOrderRowViewModel(int OrderId, DateTime OrderDate, decimal TotalAmount,
    string OrderStatus, string PaymentStatus);
public sealed record CustomerReviewCandidateViewModel(int ProductId, string ProductName, string? ImageUrl, DateTime PurchasedAt);

public sealed class ProfileFormViewModel
{
    [Required, StringLength(80, MinimumLength = 2)] public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(80, MinimumLength = 2)] public string LastName { get; set; } = string.Empty;
    [Required, Phone, StringLength(32)] public string PhoneNumber { get; set; } = string.Empty;
}

public sealed class ChangePasswordViewModel
{
    [Required] public string CurrentPassword { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 10)] public string NewPassword { get; set; } = string.Empty;
    [Required, Compare(nameof(NewPassword))] public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class CustomerOrderDetailsViewModel
{
    public int OrderId { get; init; }
    public DateTime OrderDate { get; init; }
    public string OrderStatus { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public string PaymentStatus { get; init; } = string.Empty;
    public string PaymentMethod { get; init; } = string.Empty;
    public string? TransactionReference { get; init; }
    public IReadOnlyList<CustomerOrderItemViewModel> Items { get; init; } = [];
    public string DeliveryAddress { get; init; } = string.Empty;
}

public sealed record CustomerOrderItemViewModel(int ProductId, string Name, string? ImageUrl, int Quantity,
    decimal UnitPrice, decimal Subtotal, bool CanReview);
public sealed record CustomerReviewRowViewModel(int ReviewId, int ProductId, string ProductName, string? ImageUrl,
    int Rating, string Comment, string ModerationStatus, DateTime CreatedAt);

public sealed class ProductReviewFormViewModel
{
    public int ProductId { get; set; }
    [Range(1, 5)] public int Rating { get; set; }
    [Required, StringLength(2000, MinimumLength = 5)] public string Comment { get; set; } = string.Empty;
}

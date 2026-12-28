# SnapSack E-commerce

SnapSack is an ASP.NET Core MVC application targeting .NET 10 with PostgreSQL, EF Core, Tailwind CSS, and custom cookie authentication over the existing `ApplicationUser` model. It does not use ASP.NET Core Identity user management.

## Local setup

1. Configure a local PostgreSQL connection with .NET User Secrets. `appsettings.json` contains only a placeholder:

   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SnapSackE;Username=postgres;Password=YOUR_PASSWORD"
   ```

2. Install and build the Tailwind stylesheet:

   ```bash
   npm ci
   npm run css:watch
   ```

   Run the application in another terminal:

   ```bash
   dotnet restore
   dotnet run
   ```

   Use `npm run css:build` for a minified production stylesheet. The generated file is `wwwroot/css/app.css`.

## Database migrations

The workspace has `InitialCreate`, `AdminManagement`, and `CustomerStorefront` migrations. `AdminManagement` adds product availability/creation time, review moderation state, indexes, and payment status audit records. `CustomerStorefront` adds the wishlist table and nullable checkout-time delivery address snapshot fields on orders. These migrations are not applied automatically by the application.

Check the target database and its migration history before applying migrations. On a fresh, empty database, run:

```bash
dotnet ef database update
```

For an existing database, confirm `InitialCreate` and `AdminManagement` are already represented in `__EFMigrationsHistory` before applying `CustomerStorefront`. Do not baseline an existing schema by deleting data or migrations. No database data was reset or changed here.

## Initial Admin account

Public registration always creates a Customer. Configure an initial Admin through local User Secrets or deployment environment variables. The bootstrap password must be at least 16 characters:

```bash
dotnet user-secrets set "InitialAdmin:Email" "admin@example.com"
dotnet user-secrets set "InitialAdmin:Password" "REPLACE_WITH_A_LONG_RANDOM_SECRET"
dotnet user-secrets set "InitialAdmin:FirstName" "SnapSack"
dotnet user-secrets set "InitialAdmin:LastName" "Admin"
```

The equivalent environment variables are `InitialAdmin__Email`, `InitialAdmin__Password`, `InitialAdmin__FirstName`, `InitialAdmin__LastName`, and optional `InitialAdmin__PhoneNumber`. Start the app after applying migrations. The initializer hashes the password and creates an Admin only when that email does not already exist. It does not promote an existing customer. Remove the bootstrap password from the runtime environment after the account is created.

## Admin system

The protected Area is available at `/Admin/Dashboard`. Each Area controller enforces `[Authorize(Roles = "Admin")]`; logout remains an antiforgery-protected POST. Product images are stored under `wwwroot/uploads/products` using generated names after size and JPEG/PNG/WebP signature checks. Product removal disables items with order, review, or cart references. Order status and payment status are managed independently; payment status changes are audited, and this app does not claim external gateway confirmation.

Customer access uses `[Authorize(Roles = "Customer")]`. Customer IDs are read from authentication claims for account, cart, wishlist, address, order, and review operations. Password reset by email is not implemented.

## Customer storefront

The public catalog is available at `/Catalog/Products`; customers can use `/Cart`, `/Wishlist`, `/Checkout`, `/Orders`, `/Addresses`, and `/Reviews` after signing in. Checkout creates a pending order and payment record, checks stock in a serializable transaction, and saves a delivery address snapshot. It does not charge a card or claim a bank transfer has been verified.

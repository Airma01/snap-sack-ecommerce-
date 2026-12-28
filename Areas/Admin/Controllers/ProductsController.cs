using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class ProductsController(
    AppDbContext dbContext,
    ProductImageStorage imageStorage,
    ILogger<ProductsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, string? availability,
        string sort = "newest", int page = 1, CancellationToken cancellationToken = default)
    {
        search = CleanSearch(search);
        availability = availability is "available" or "unavailable" ? availability : null;
        sort = sort is "name" or "price-asc" or "price-desc" or "stock" ? sort : "newest";
        var query = dbContext.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(product => product.Name.ToLower().Contains(term));
        }
        if (categoryId is > 0) query = query.Where(product => product.CategoryId == categoryId);
        if (availability == "available") query = query.Where(product => product.IsAvailable && product.StockQuantity > 0);
        if (availability == "unavailable") query = query.Where(product => !product.IsAvailable || product.StockQuantity <= 0);
        query = sort switch
        {
            "name" => query.OrderBy(product => product.Name),
            "price-asc" => query.OrderBy(product => product.Price),
            "price-desc" => query.OrderByDescending(product => product.Price),
            "stock" => query.OrderBy(product => product.StockQuantity),
            _ => query.OrderByDescending(product => product.CreatedAt)
        };

        var routeValues = new Dictionary<string, string?>
        {
            ["search"] = search,
            ["categoryId"] = categoryId?.ToString(),
            ["availability"] = availability,
            ["sort"] = sort
        };
        var (products, pagination) = await AdminPaging.ApplyAsync(
            query.Select(product => new ProductListRow(product.ProductId, product.Name, product.ImageUrl,
                product.Category!.Name, product.Price, product.StockQuantity, product.IsAvailable, product.CreatedAt)),
            page, routeValues, cancellationToken);
        var categories = await dbContext.Categories.AsNoTracking().OrderBy(category => category.Name)
            .Select(category => new SelectListItem(category.Name, category.CategoryId.ToString()))
            .ToListAsync(cancellationToken);
        return View(new ProductListViewModel
        {
            Products = products,
            Categories = categories,
            Search = search,
            CategoryId = categoryId,
            Availability = availability,
            Sort = sort,
            Pagination = pagination
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View(new ProductFormViewModel { Categories = await GetCategoriesAsync(cancellationToken) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Create(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await CategoryExistsAsync(model.CategoryId, cancellationToken))
            ModelState.AddModelError(nameof(model.CategoryId), "Choose an existing category.");
        if (!ModelState.IsValid) return await FormViewAsync(model, cancellationToken);

        string? savedImage = null;
        try
        {
            if (model.ImageUpload is not null)
                savedImage = await imageStorage.SaveAsync(model.ImageUpload, cancellationToken);

            var product = new Product
            {
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                StockQuantity = model.StockQuantity,
                IsAvailable = model.IsAvailable,
                CategoryId = model.CategoryId,
                ImageUrl = savedImage,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.Products.Add(product);
            await dbContext.SaveChangesAsync(cancellationToken);
            TempData["SuccessMessage"] = "Product created.";
            return RedirectToAction(nameof(Details), new { id = product.ProductId });
        }
        catch (ImageUploadException exception)
        {
            ModelState.AddModelError(nameof(model.ImageUpload), exception.Message);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not create a product.");
            ModelState.AddModelError(string.Empty, "The product could not be saved. Please try again.");
        }

        if (savedImage is not null) await imageStorage.DeleteIfManagedAsync(savedImage);
        return await FormViewAsync(model, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.AsNoTracking().SingleOrDefaultAsync(item => item.ProductId == id, cancellationToken);
        if (product is null) return NotFound();
        return View(new ProductFormViewModel
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            IsAvailable = product.IsAvailable,
            CurrentImageUrl = product.ImageUrl,
            Categories = await GetCategoriesAsync(cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await CategoryExistsAsync(model.CategoryId, cancellationToken))
            ModelState.AddModelError(nameof(model.CategoryId), "Choose an existing category.");
        var product = await dbContext.Products.SingleOrDefaultAsync(item => item.ProductId == id, cancellationToken);
        if (product is null) return NotFound();
        if (!ModelState.IsValid)
        {
            model.ProductId = id;
            model.CurrentImageUrl = product.ImageUrl;
            return await FormViewAsync(model, cancellationToken);
        }

        string? newImage = null;
        var oldImage = product.ImageUrl;
        try
        {
            if (model.ImageUpload is not null)
                newImage = await imageStorage.SaveAsync(model.ImageUpload, cancellationToken);

            product.Name = model.Name.Trim();
            product.Description = model.Description.Trim();
            product.Price = model.Price;
            product.StockQuantity = model.StockQuantity;
            product.CategoryId = model.CategoryId;
            product.IsAvailable = model.IsAvailable;
            if (newImage is not null) product.ImageUrl = newImage;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (ImageUploadException exception)
        {
            ModelState.AddModelError(nameof(model.ImageUpload), exception.Message);
            model.ProductId = id;
            model.CurrentImageUrl = oldImage;
            return await FormViewAsync(model, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not update product {ProductId}.", id);
            if (newImage is not null) await imageStorage.DeleteIfManagedAsync(newImage);
            ModelState.AddModelError(string.Empty, "The product could not be saved. Please try again.");
            model.ProductId = id;
            model.CurrentImageUrl = oldImage;
            return await FormViewAsync(model, cancellationToken);
        }

        if (newImage is not null && oldImage != newImage
            && !await dbContext.Products.AsNoTracking().AnyAsync(item => item.ImageUrl == oldImage && item.ProductId != id, cancellationToken))
            await imageStorage.DeleteIfManagedAsync(oldImage);

        TempData["SuccessMessage"] = "Product updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.AsNoTracking()
            .Where(item => item.ProductId == id)
            .Select(item => new ProductDetailsViewModel(item.ProductId, item.Name, item.Description, item.Price,
                item.StockQuantity, item.IsAvailable, item.ImageUrl, item.CreatedAt, item.Category!.Name,
                item.OrderItems.Count))
            .SingleOrDefaultAsync(cancellationToken);
        return product is null ? NotFound() : View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(item => item.ProductId == id, cancellationToken);
        if (product is null) return NotFound();

        var hasReferences = await dbContext.OrderItems.AnyAsync(item => item.ProductId == id, cancellationToken)
            || await dbContext.Reviews.AnyAsync(item => item.ProductId == id, cancellationToken)
            || await dbContext.CartItems.AnyAsync(item => item.ProductId == id, cancellationToken);
        if (hasReferences)
        {
            product.IsAvailable = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            TempData["SuccessMessage"] = "This product is referenced by existing records, so it was marked unavailable instead of deleted.";
            return RedirectToAction(nameof(Index));
        }

        var image = product.ImageUrl;
        dbContext.Products.Remove(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (image is not null && !await dbContext.Products.AsNoTracking().AnyAsync(item => item.ImageUrl == image, cancellationToken))
            await imageStorage.DeleteIfManagedAsync(image);
        TempData["SuccessMessage"] = "Product deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormViewAsync(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        model.Categories = await GetCategoriesAsync(cancellationToken);
        return View(model.ProductId == 0 ? "Create" : "Edit", model);
    }

    private Task<List<SelectListItem>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        dbContext.Categories.AsNoTracking().OrderBy(category => category.Name)
            .Select(category => new SelectListItem(category.Name, category.CategoryId.ToString()))
            .ToListAsync(cancellationToken);

    private Task<bool> CategoryExistsAsync(int categoryId, CancellationToken cancellationToken) =>
        dbContext.Categories.AnyAsync(category => category.CategoryId == categoryId, cancellationToken);

    private static string? CleanSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)];
}

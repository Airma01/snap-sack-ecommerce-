using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class CategoriesController(AppDbContext dbContext, ILogger<CategoriesController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        search = CleanSearch(search);
        var query = dbContext.Categories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(category => category.Name.ToLower().Contains(term)
                || category.Description.ToLower().Contains(term));
        }

        var (categories, pagination) = await AdminPaging.ApplyAsync(
            query.OrderBy(category => category.Name)
                .Select(category => new CategoryListRow(category.CategoryId, category.Name,
                    category.Description, category.Products.Count)),
            page, new Dictionary<string, string?> { ["search"] = search }, cancellationToken);
        return View(new CategoryListViewModel { Categories = categories, Search = search, Pagination = pagination });
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Description = model.Description?.Trim() ?? string.Empty;
        if (ModelState.IsValid && await NameExistsAsync(model.Name, null, cancellationToken))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
        if (!ModelState.IsValid) return View(model);

        try
        {
            var category = new Category { Name = model.Name, Description = model.Description };
            dbContext.Categories.Add(category);
            await dbContext.SaveChangesAsync(cancellationToken);
            TempData["SuccessMessage"] = "Category created.";
            return RedirectToAction(nameof(Details), new { id = category.CategoryId });
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            return View(model);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not create a category.");
            ModelState.AddModelError(string.Empty, "The category could not be saved. Please try again.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking()
            .SingleOrDefaultAsync(item => item.CategoryId == id, cancellationToken);
        return category is null ? NotFound() : View(new CategoryFormViewModel
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.SingleOrDefaultAsync(item => item.CategoryId == id, cancellationToken);
        if (category is null) return NotFound();
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Description = model.Description?.Trim() ?? string.Empty;
        if (ModelState.IsValid && await NameExistsAsync(model.Name, id, cancellationToken))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
        if (!ModelState.IsValid)
        {
            model.CategoryId = id;
            return View(model);
        }

        category.Name = model.Name;
        category.Description = model.Description;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            model.CategoryId = id;
            return View(model);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not update category {CategoryId}.", id);
            ModelState.AddModelError(string.Empty, "The category could not be saved. Please try again.");
            model.CategoryId = id;
            return View(model);
        }

        TempData["SuccessMessage"] = "Category updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking()
            .Where(item => item.CategoryId == id)
            .Select(item => new
            {
                item.CategoryId,
                item.Name,
                item.Description,
                ProductCount = item.Products.Count,
                Products = item.Products.OrderByDescending(product => product.CreatedAt).Take(50)
                    .Select(product => new ProductListRow(product.ProductId, product.Name, product.ImageUrl,
                        item.Name, product.Price, product.StockQuantity, product.IsAvailable, product.CreatedAt)).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (category is null) return NotFound();
        return View(new CategoryDetailsViewModel(category.CategoryId, category.Name, category.Description,
            category.ProductCount, category.Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.SingleOrDefaultAsync(item => item.CategoryId == id, cancellationToken);
        if (category is null) return NotFound();
        if (await dbContext.Products.AnyAsync(product => product.CategoryId == id, cancellationToken))
        {
            TempData["ErrorMessage"] = "This category still has products. Reassign or remove those products before deleting it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        dbContext.Categories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken cancellationToken) =>
        dbContext.Categories.AnyAsync(category => category.Name == name
            && (exceptId == null || category.CategoryId != exceptId), cancellationToken);

    private static string? CleanSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)];
}

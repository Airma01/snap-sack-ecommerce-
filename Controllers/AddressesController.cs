using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class AddressesController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var addresses = await dbContext.Addresses.AsNoTracking()
            .Where(address => address.UserId == userId)
            .OrderByDescending(address => address.IsDefault)
            .ThenBy(address => address.AddressId)
            .Select(address => new AddressRowViewModel(address.AddressId, address.City, address.SubCity,
                address.SpecificAddress, address.PhoneNumber, address.IsDefault))
            .ToListAsync(cancellationToken);
        return View(addresses);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new AddressFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AddressFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View("Form", model);
        var userId = GetUserId();
        if (model.IsDefault)
            await dbContext.Addresses.Where(address => address.UserId == userId && address.IsDefault)
                .ExecuteUpdateAsync(setters => setters.SetProperty(address => address.IsDefault, false), cancellationToken);
        dbContext.Addresses.Add(new Address
        {
            UserId = userId,
            City = model.City.Trim(),
            SubCity = model.SubCity.Trim(),
            SpecificAddress = model.SpecificAddress.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            IsDefault = model.IsDefault
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Delivery address saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var address = await dbContext.Addresses.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AddressId == id && item.UserId == GetUserId(), cancellationToken);
        if (address is null) return NotFound();
        if (await dbContext.Orders.AsNoTracking().AnyAsync(
                order => order.AddressId == id && order.DeliveryCity == null, cancellationToken))
        {
            TempData["ErrorMessage"] = "This address belongs to an older order and is locked to preserve delivery history. Add a new address for future orders.";
            return RedirectToAction(nameof(Index));
        }
        return View("Form", new AddressFormViewModel
        {
            AddressId = address.AddressId,
            City = address.City,
            SubCity = address.SubCity,
            SpecificAddress = address.SpecificAddress,
            PhoneNumber = address.PhoneNumber,
            IsDefault = address.IsDefault
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AddressFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.AddressId) return BadRequest();
        if (!ModelState.IsValid) return View("Form", model);
        var userId = GetUserId();
        var address = await dbContext.Addresses.SingleOrDefaultAsync(
            item => item.AddressId == id && item.UserId == userId, cancellationToken);
        if (address is null) return NotFound();
        var referencedByLegacyOrder = await dbContext.Orders.AsNoTracking()
            .AnyAsync(order => order.AddressId == id && order.DeliveryCity == null, cancellationToken);
        if (referencedByLegacyOrder)
        {
            TempData["ErrorMessage"] = "This address is part of an older order and can’t be changed without changing its delivery history. Add a new address for future orders.";
            return RedirectToAction(nameof(Index));
        }
        if (model.IsDefault)
            await dbContext.Addresses.Where(item => item.UserId == userId && item.IsDefault && item.AddressId != id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsDefault, false), cancellationToken);
        address.City = model.City.Trim();
        address.SubCity = model.SubCity.Trim();
        address.SpecificAddress = model.SpecificAddress.Trim();
        address.PhoneNumber = model.PhoneNumber.Trim();
        address.IsDefault = model.IsDefault;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Delivery address updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var address = await dbContext.Addresses.SingleOrDefaultAsync(
            item => item.AddressId == id && item.UserId == GetUserId(), cancellationToken);
        if (address is null) return NotFound();
        if (await dbContext.Orders.AnyAsync(order => order.AddressId == id, cancellationToken))
        {
            TempData["ErrorMessage"] = "This address is linked to an order and can’t be deleted. Add another address for future deliveries.";
            return RedirectToAction(nameof(Index));
        }
        dbContext.Addresses.Remove(address);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Delivery address removed.";
        return RedirectToAction(nameof(Index));
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

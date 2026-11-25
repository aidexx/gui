using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MvcRental.Models;
using MvcRental.ViewModels;
using MvcRental.Data;
using MvcRental.Models.Catalog;

namespace MvcRental.Controllers;

public class CatalogController : Controller
{
    private readonly RentalDbContext _db;

    public CatalogController(RentalDbContext db)
    {
        _db = db;
    }

    // ---------- Browsing (everyone) ----------

    // GET /Catalog?search=tent&categoryId=1&locationId=2
    public async Task<IActionResult> Index(string? search, int? categoryId, int? locationId)
    {
        IQueryable<Equipment> query = _db.Equipment.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(e => e.Description.Contains(term) || e.InventoryNumber.Contains(term));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId);
        }

        if (locationId.HasValue)
        {
            query = query.Where(e => e.Units.Any(u =>
                u.Status == UnitStatus.Available && u.CurrentLocationId == locationId));
        }

        var items = await query
            .OrderBy(e => e.Category.Name)
            .ThenBy(e => e.InventoryNumber)
            .Select(e => new CatalogItemViewModel
            {
                Id = e.Id,
                InventoryNumber = e.InventoryNumber,
                Description = e.Description,
                Name = e.Name,
                CategoryName = e.Category.Name,
                YearOfPurchase = e.YearOfPurchase,
                DailyRentalCost = e.DailyRentalCost,
                TotalUnits = e.Units.Count(u => u.Status != UnitStatus.Withdrawn),
                AvailableUnits = e.Units.Count(u =>
                    u.Status == UnitStatus.Available &&
                    (locationId == null || u.CurrentLocationId == locationId))
            })
            .ToListAsync();

        var vm = new CatalogIndexViewModel
        {
            Search = search,
            CategoryId = categoryId,
            LocationId = locationId,
            Items = items,
            Categories = await CategoryListAsync(),
            Locations = await LocationListAsync()
        };

        return View(vm);
    }

    // GET /Catalog/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (equipment == null)
        {
            return NotFound();
        }

        var availability = await _db.EquipmentUnits
            .AsNoTracking()
            .Where(u => u.EquipmentId == id
                        && u.Status == UnitStatus.Available
                        && u.CurrentLocationId != null)
            .GroupBy(u => new
            {
                LocationId = u.CurrentLocationId!.Value,
                u.CurrentLocation!.Name,
                u.CurrentLocation.City
            })
            .Select(g => new LocationAvailabilityViewModel
            {
                LocationId = g.Key.LocationId,
                LocationName = g.Key.Name,
                City = g.Key.City,
                AvailableUnits = g.Count()
            })
            .OrderBy(a => a.LocationName)
            .ToListAsync();

        var vm = new CatalogDetailsViewModel
        {
            Id = equipment.Id,
            InventoryNumber = equipment.InventoryNumber,
            Description = equipment.Description,
            CategoryName = equipment.Category.Name,
            YearOfPurchase = equipment.YearOfPurchase,
            PurchasePrice = equipment.PurchasePrice,
            DailyRentalCost = equipment.DailyRentalCost,
            TotalUnits = await _db.EquipmentUnits
                .CountAsync(u => u.EquipmentId == id && u.Status != UnitStatus.Withdrawn),
            Availability = availability
        };

        if (User.IsInRole(AppRoles.Administrator))
        {
            vm.Locations = await LocationListAsync();
        }

        return View(vm);
    }

    // ---------- Administration ----------

    // GET /Catalog/Create
    public async Task<IActionResult> Create()
    {
        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if (!isAdmin)
        {
            return Unauthorized();
        }

        var vm = new EquipmentFormViewModel();
        await LoadFormListsAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EquipmentFormViewModel vm)
    {
        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if ( !isAdmin)
        {
            return Unauthorized();
        }

        await ValidateFormAsync(vm, isCreate: true);

        if (!ModelState.IsValid)
        {
            await LoadFormListsAsync(vm);
            return View(vm);
        }

        var equipment = new Equipment
        {
            InventoryNumber = vm.InventoryNumber.Trim(),
            Name = vm.Name.Trim(),
            Description = vm.Description.Trim(),
            YearOfPurchase = vm.YearOfPurchase,
            PurchasePrice = vm.PurchasePrice,
            DailyRentalCost = vm.DailyRentalCost
        };

        await ApplyCategoryAsync(equipment, vm);

        // A batch contains Quantity individual units, all starting at the chosen location.
        for (int number = 1; number <= vm.Quantity; number++)
        {
            equipment.Units.Add(new EquipmentUnit
            {
                UnitNumber = number,
                Status = UnitStatus.Available,
                CurrentLocationId = vm.InitialLocationId
            });
        }

        _db.Equipment.Add(equipment);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Most likely another administrator created the same inventory number at the same time.
            _db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty,
                "The equipment could not be saved. The inventory number may already exist.");
            await LoadFormListsAsync(vm);
            return View(vm);
        }

        TempData["Message"] = $"Equipment {equipment.InventoryNumber} was created with {vm.Quantity} unit(s).";
        return RedirectToAction(nameof(Details), new { id = equipment.Id });
    }

    // GET /Catalog/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if (!isAdmin)
        {
            return Unauthorized();
        }

        if (id == null)
        {
            return NotFound();
        }

        var equipment = await _db.Equipment.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null)
        {
            return NotFound();
        }

        var vm = new EquipmentFormViewModel
        {
            Id = equipment.Id,
            InventoryNumber = equipment.InventoryNumber,
            Name = equipment.Name,
            Description = equipment.Description,
            CategoryId = equipment.CategoryId,
            YearOfPurchase = equipment.YearOfPurchase,
            PurchasePrice = equipment.PurchasePrice,
            DailyRentalCost = equipment.DailyRentalCost,
            RowVersion = equipment.RowVersion
        };

        await LoadFormListsAsync(vm);
        return View(vm);
    }

    // POST /Catalog/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EquipmentFormViewModel vm)
    {
        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if (!isAdmin)
        {
            return Unauthorized();
        }

        if (id != vm.Id)
        {
            return NotFound();
        }

        await ValidateFormAsync(vm, isCreate: false);

        if (!ModelState.IsValid)
        {
            await LoadFormListsAsync(vm);
            return View(vm);
        }

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null)
        {
            return NotFound();
        }

        // Optimistic concurrency: the update succeeds only if the row still has the version
        // the administrator opened in the form.
        _db.Entry(equipment).Property(e => e.RowVersion).OriginalValue = vm.RowVersion;

        equipment.InventoryNumber = vm.InventoryNumber.Trim();
        equipment.Description = vm.Description.Trim();
        equipment.Name = vm.Name.Trim();
        equipment.YearOfPurchase = vm.YearOfPurchase;
        equipment.PurchasePrice = vm.PurchasePrice;
        equipment.DailyRentalCost = vm.DailyRentalCost;
        await ApplyCategoryAsync(equipment, vm);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var databaseValues = await ex.Entries.Single().GetDatabaseValuesAsync();

            if (databaseValues == null)
            {
                ModelState.AddModelError(string.Empty,
                    "This equipment was deleted by another administrator.");
            }
            else
            {
                ModelState.AddModelError(string.Empty,
                    "This equipment was modified by another administrator while you were editing it. " +
                    "Press Save again to overwrite their changes, or go back to the list to discard yours.");

                // Show the new version token in the hidden field so a second Save overwrites.
                vm.RowVersion = (byte[])databaseValues[nameof(Equipment.RowVersion)]!;
                ModelState.Remove(nameof(EquipmentFormViewModel.RowVersion));
            }

            _db.ChangeTracker.Clear();
            await LoadFormListsAsync(vm);
            return View(vm);
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty,
                "The equipment could not be saved. The inventory number may already exist.");
            await LoadFormListsAsync(vm);
            return View(vm);
        }

        TempData["Message"] = "Equipment was updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Catalog/AddUnits/5  (adds units to an existing batch)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUnits(int id, int count, int locationId)
    {
        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if (!isAdmin)
        {
            return Unauthorized();
        }

        if (!await _db.Equipment.AnyAsync(e => e.Id == id))
        {
            return NotFound();
        }

        if (count < 1 || count > 1000)
        {
            TempData["Error"] = "The number of units must be between 1 and 1000.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!await _db.RentalLocations.AnyAsync(l => l.Id == locationId))
        {
            TempData["Error"] = "Choose an existing rental location.";
            return RedirectToAction(nameof(Details), new { id });
        }

        int lastNumber = await _db.EquipmentUnits
            .Where(u => u.EquipmentId == id)
            .MaxAsync(u => (int?)u.UnitNumber) ?? 0;

        for (int i = 1; i <= count; i++)
        {
            _db.EquipmentUnits.Add(new EquipmentUnit
            {
                EquipmentId = id,
                UnitNumber = lastNumber + i,
                Status = UnitStatus.Available,
                CurrentLocationId = locationId
            });
        }

        try
        {
            await _db.SaveChangesAsync();
            TempData["Message"] = $"{count} unit(s) added.";
        }
        catch (DbUpdateException)
        {
            // Another administrator added units at the same moment (unit numbers collided).
            TempData["Error"] = "Units were added by someone else at the same time. Please try again.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /Catalog/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {

        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if (!isAdmin)
        {
            return Unauthorized();
        }

        if (id == null)
        {
            return NotFound();
        }

        var vm = await _db.Equipment
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EquipmentDeleteViewModel
            {
                Id = e.Id,
                InventoryNumber = e.InventoryNumber,
                Name = e.Name,
                Description = e.Description,
                UnitCount = e.Units.Count,
                RowVersion = e.RowVersion
            })
            .FirstOrDefaultAsync();

        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    // POST /Catalog/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(EquipmentDeleteViewModel vm)
    {
        var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

        if (!isAdmin)
        {
            return Unauthorized();
        }

        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == vm.Id);
        if (equipment == null)
        {
            TempData["Message"] = "The equipment was already deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Equipment that has been rented or moved keeps its history and cannot be deleted.
        bool hasHistory =
            await _db.Rentals.AnyAsync(r => r.EquipmentUnit.EquipmentId == vm.Id) ||
            await _db.EquipmentTransfers.AnyAsync(t => t.EquipmentUnit.EquipmentId == vm.Id);

        if (hasHistory)
        {
            TempData["Error"] = "This equipment has rental or transfer history and cannot be deleted.";
            return RedirectToAction(nameof(Details), new { id = vm.Id });
        }

        _db.Entry(equipment).Property(e => e.RowVersion).OriginalValue = vm.RowVersion;
        _db.Equipment.Remove(equipment); // units are deleted by the cascade

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "The equipment was modified or deleted by another administrator. Check it and try again.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "The equipment could not be deleted because it is still referenced.";
            return RedirectToAction(nameof(Details), new { id = vm.Id });
        }

        TempData["Message"] = "Equipment was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Helpers ----------

    private async Task ValidateFormAsync(EquipmentFormViewModel vm, bool isCreate)
    {
        bool hasNewCategory = !string.IsNullOrWhiteSpace(vm.NewCategoryName);

        if (!hasNewCategory)
        {
            if (vm.CategoryId == null)
            {
                ModelState.AddModelError(nameof(vm.CategoryId), "Choose a category or enter a new one.");
            }
            else if (!await _db.EquipmentCategories.AnyAsync(c => c.Id == vm.CategoryId))
            {
                ModelState.AddModelError(nameof(vm.CategoryId), "The selected category does not exist.");
            }
        }

        if (isCreate)
        {
            if (vm.InitialLocationId == null)
            {
                ModelState.AddModelError(nameof(vm.InitialLocationId), "Choose the initial location of the units.");
            }
            else if (!await _db.RentalLocations.AnyAsync(l => l.Id == vm.InitialLocationId))
            {
                ModelState.AddModelError(nameof(vm.InitialLocationId), "The selected location does not exist.");
            }
        }

        if (!string.IsNullOrWhiteSpace(vm.InventoryNumber))
        {
            string inventoryNumber = vm.InventoryNumber.Trim();
            bool duplicate = await _db.Equipment
                .AnyAsync(e => e.InventoryNumber == inventoryNumber && e.Id != vm.Id);

            if (duplicate)
            {
                ModelState.AddModelError(nameof(vm.InventoryNumber), "This inventory number is already used.");
            }
        }
    }

    /// <summary>Uses the typed new category (creating it if needed) or the selected one.</summary>
    private async Task ApplyCategoryAsync(Equipment equipment, EquipmentFormViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.NewCategoryName))
        {
            equipment.CategoryId = vm.CategoryId!.Value;
            return;
        }

        string name = vm.NewCategoryName.Trim();
        var category = await _db.EquipmentCategories.FirstOrDefaultAsync(c => c.Name == name);

        if (category == null)
        {
            category = new EquipmentCategory { Name = name };
            _db.EquipmentCategories.Add(category);
        }

        equipment.Category = category;
    }

    private async Task LoadFormListsAsync(EquipmentFormViewModel vm)
    {
        vm.Categories = await CategoryListAsync();
        vm.Locations = await LocationListAsync();
    }

    private async Task<List<SelectListItem>> CategoryListAsync() =>
        await _db.EquipmentCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();

    private async Task<List<SelectListItem>> LocationListAsync() =>
        await _db.RentalLocations
            .AsNoTracking()
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem(l.Name + ", " + l.City, l.Id.ToString()))
            .ToListAsync();
}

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
                UnitId = u.EquipmentId,
                LocationId = u.CurrentLocationId!.Value,
                u.CurrentLocation!.Name,
                u.CurrentLocation.City
            })
            .Select(g => new LocationAvailabilityViewModel
            {
                UnitId = g.Key.UnitId,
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
            Name = equipment.Name,
            InventoryNumber = equipment.InventoryNumber,
            Description = equipment.Description,
            CategoryName = equipment.Category.Name,
            YearOfPurchase = equipment.YearOfPurchase,
            PurchasePrice = equipment.PurchasePrice,
            DailyRentalCost = equipment.DailyRentalCost,
            TotalUnits = await _db.EquipmentUnits
                .CountAsync(u => u.EquipmentId == id && u.Status != UnitStatus.Withdrawn),
            Availability = availability,
            //Locations = await _db.RentalLocations.Where(l => l.Id == equipment.Id).ToListAsync(),
        };

        if (HttpContext.Session.GetInt32("IsAdmin") == 1)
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

    // POST /Catalog/AddUnits/5
    // Sets the number of available units of this equipment at the given location to `count`.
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

        if (count < 0 || count > 1000)
        {
            TempData["Error"] = "The number of units must be between 0 and 1000.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!await _db.RentalLocations.AnyAsync(l => l.Id == locationId))
        {
            TempData["Error"] = "Choose an existing rental location.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Units that are physically here and free. Rented or withdrawn units are never touched.
        var atLocation = await _db.EquipmentUnits
            .Where(u => u.EquipmentId == id
                        && u.CurrentLocationId == locationId
                        && u.Status == UnitStatus.Available)
            .OrderByDescending(u => u.UnitNumber)
            .ToListAsync();

        int difference = count - atLocation.Count;

        if (difference == 0)
        {
            TempData["Message"] = "The number of units at this location is already " + count + ".";
            return RedirectToAction(nameof(Details), new { id });
        }

        int added = 0, deleted = 0, withdrawn = 0;

        if (difference > 0)
        {
            // Numbers are never reused: the maximum includes withdrawn units too.
            int lastNumber = await _db.EquipmentUnits
                .Where(u => u.EquipmentId == id)
                .MaxAsync(u => (int?)u.UnitNumber) ?? 0;

            for (int i = 1; i <= difference; i++)
            {
                _db.EquipmentUnits.Add(new EquipmentUnit
                {
                    EquipmentId = id,
                    UnitNumber = lastNumber + i,
                    Status = UnitStatus.Available,
                    CurrentLocationId = locationId
                });
            }

            added = difference;
        }
        else
        {
            // Remove the highest unit numbers first.
            var toRemove = atLocation.Take(-difference).ToList();
            var ids = toRemove.Select(u => u.Id).ToList();

            // Units with rental or transfer history are kept (as withdrawn) so the history stays valid.
            var usedInRentals = await _db.Rentals
                .Where(r => ids.Contains(r.EquipmentUnit.Id))
                .Select(r => r.EquipmentUnit.Id)
                .ToListAsync();

            var usedInTransfers = await _db.EquipmentTransfers
                .Where(t => ids.Contains(t.EquipmentUnit.Id))
                .Select(t => t.EquipmentUnit.Id)
                .ToListAsync();

            var withHistory = usedInRentals.Concat(usedInTransfers).ToHashSet();

            foreach (var unit in toRemove)
            {
                if (withHistory.Contains(unit.Id))
                {
                    unit.Status = UnitStatus.Withdrawn;
                    unit.CurrentLocationId = null;
                    withdrawn++;
                }
                else
                {
                    _db.EquipmentUnits.Remove(unit);
                    deleted++;
                }
            }
        }

        try
        {
            await _db.SaveChangesAsync();

            TempData["Message"] = difference > 0
                ? $"{added} unit(s) added."
                : $"{deleted} unit(s) deleted" + (withdrawn > 0 ? $", {withdrawn} withdrawn (they have rental or transfer history)." : ".");
        }
        catch (DbUpdateException)
        {
            // Another administrator changed the units at the same moment, or a unit is still referenced.
            _db.ChangeTracker.Clear();
            TempData["Error"] = "The units were changed by someone else at the same time. Please try again.";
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

    private bool IsAdmin => HttpContext.Session.GetInt32("IsAdmin") == 1;

    // ---------- Rental locations (administrators) ----------

    // GET /Catalog/Locations
    public async Task<IActionResult> Locations()
    {
        if (!IsAdmin) return Unauthorized();

        var items = await _db.RentalLocations
            .AsNoTracking()
            .OrderBy(l => l.Name)
            .Select(l => new LocationListItemViewModel
            {
                Id = l.Id,
                Name = l.Name,
                City = l.City,
                UnitCount = _db.EquipmentUnits.Count(u => u.CurrentLocationId == l.Id)
            })
            .ToListAsync();

        return View(items);
    }

    // GET /Catalog/CreateLocation
    public IActionResult CreateLocation()
    {
        if (!IsAdmin) return Unauthorized();
        return View("LocationForm", new LocationFormViewModel());
    }

    // POST /Catalog/CreateLocation
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLocation(LocationFormViewModel vm)
    {
        if (!IsAdmin) return Unauthorized();

        await ValidateLocationAsync(vm);
        if (!ModelState.IsValid) return View("LocationForm", vm);

        _db.RentalLocations.Add(new RentalLocation
        {
            Name = vm.Name.Trim(),
            City = vm.City.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Message"] = $"Location {vm.Name.Trim()} was created.";
        return RedirectToAction(nameof(Locations));
    }

    // GET /Catalog/EditLocation/5
    public async Task<IActionResult> EditLocation(int? id)
    {
        if (!IsAdmin) return Unauthorized();
        if (id == null) return NotFound();

        var location = await _db.RentalLocations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (location == null) return NotFound();

        return View("LocationForm", new LocationFormViewModel
        {
            Id = location.Id,
            Name = location.Name,
            City = location.City
        });
    }

    // POST /Catalog/EditLocation/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLocation(int id, LocationFormViewModel vm)
    {
        if (!IsAdmin) return Unauthorized();
        if (id != vm.Id) return NotFound();

        await ValidateLocationAsync(vm);
        if (!ModelState.IsValid) return View("LocationForm", vm);

        var location = await _db.RentalLocations.FirstOrDefaultAsync(l => l.Id == id);
        if (location == null) return NotFound();

        location.Name = vm.Name.Trim();
        location.City = vm.City.Trim();
        await _db.SaveChangesAsync();

        TempData["Message"] = "Location was updated.";
        return RedirectToAction(nameof(Locations));
    }

    // GET /Catalog/DeleteLocation/5
    public async Task<IActionResult> DeleteLocation(int? id)
    {
        if (!IsAdmin) return Unauthorized();
        if (id == null) return NotFound();

        var vm = await _db.RentalLocations
            .AsNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new LocationDeleteViewModel
            {
                Id = l.Id,
                Name = l.Name,
                City = l.City,
                UnitCount = _db.EquipmentUnits.Count(u => u.CurrentLocationId == l.Id)
            })
            .FirstOrDefaultAsync();

        if (vm == null) return NotFound();
        return View(vm);
    }

    // POST /Catalog/DeleteLocation/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLocation(int id)
    {
        if (!IsAdmin) return Unauthorized();

        var location = await _db.RentalLocations.FirstOrDefaultAsync(l => l.Id == id);
        if (location == null)
        {
            TempData["Message"] = "The location was already deleted.";
            return RedirectToAction(nameof(Locations));
        }

        // Units currently stored here would be left without a location.
        if (await _db.EquipmentUnits.AnyAsync(u => u.CurrentLocationId == id))
        {
            TempData["Error"] = "This location still holds equipment units. Move them elsewhere first.";
            return RedirectToAction(nameof(Locations));
        }

        _db.RentalLocations.Remove(location);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Foreign keys from rentals or transfers that used this location.
            _db.ChangeTracker.Clear();
            TempData["Error"] = "This location is used in rental or transfer history and cannot be deleted.";
            return RedirectToAction(nameof(Locations));
        }

        TempData["Message"] = "Location was deleted.";
        return RedirectToAction(nameof(Locations));
    }

    private async Task ValidateLocationAsync(LocationFormViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Name) || string.IsNullOrWhiteSpace(vm.City)) return;

        string name = vm.Name.Trim();
        string city = vm.City.Trim();

        bool duplicate = await _db.RentalLocations
            .AnyAsync(l => l.Name == name && l.City == city && l.Id != vm.Id);

        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "A location with this name already exists in this city.");
        }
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

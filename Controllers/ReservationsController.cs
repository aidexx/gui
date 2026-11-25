using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MvcRental.Models;
using MvcRental.ViewModels;
using MvcRental.Data;
using MvcRental.Models.Rentals;

namespace MvcRental.Controllers;

/// <summary>
/// A reservation is a rental that starts immediately: one unit is taken from a location,
/// the cost is paid from the user's account, and the unit is returned later
/// (by default to the same location, optionally to another one).
/// </summary>
public class ReservationsController : Controller
{
    private readonly RentalDbContext _db;

    public ReservationsController(RentalDbContext db)
    {
        _db = db;
    }

    private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

    private bool IsAdmin => HttpContext.Session.GetInt32("IsAdmin") == 1;

    // ---------- Lists ----------

    // GET /Reservations  (the current user's reservations)
    public async Task<IActionResult> Index()
    {
        var items = await Project(_db.Rentals.AsNoTracking().Where(r => r.UserId == CurrentUserId))
            .ToListAsync();

        return View(new ReservationListViewModel { ShowUser = false, Items = items });
    }

    // GET /Reservations/All?onlyOpen=true  (administrators: all reservations)
    public async Task<IActionResult> All(bool onlyOpen = false)
    {
        if (HttpContext.Session.GetInt32("IsAdmin") != 1)
        {
            return Unauthorized();
        }
        IQueryable<Rental> query = _db.Rentals.AsNoTracking();

        if (onlyOpen)
        {
            query = query.Where(r => r.ActualReturnDate == null);
        }

        var items = await Project(query).ToListAsync();

        return View(new ReservationListViewModel { ShowUser = true, OnlyOpen = onlyOpen, Items = items });
    }

    // GET /Reservations/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var item = await Project(_db.Rentals.AsNoTracking()
                .Where(r => r.Id == id && (IsAdmin || r.UserId == CurrentUserId)))
            .FirstOrDefaultAsync();

        if (item == null)
        {
            return NotFound();
        }

        return View(item);
    }

    // ---------- Renting ----------

    // GET /Reservations/Create?equipmentId=5
    public async Task<IActionResult> Create(int equipmentId)
    {
        var vm = await BuildCreateViewModelAsync(equipmentId, new CreateReservationViewModel
        {
            PlannedReturnDate = DateTime.UtcNow.Date.AddDays(1)
        });

        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    // POST /Reservations/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReservationViewModel vm)
    {
        DateTime now = DateTime.UtcNow;
        DateTime today = now.Date;

        if (vm.PlannedReturnDate.Date < today)
        {
            ModelState.AddModelError(nameof(vm.PlannedReturnDate), "The return date cannot be in the past.");
        }

        if (!ModelState.IsValid)
        {
            return await ReloadCreateViewAsync(vm);
        }

        var equipment = await _db.Equipment.AsNoTracking().FirstOrDefaultAsync(e => e.Id == vm.EquipmentId);
        if (equipment == null)
        {
            return NotFound();
        }

        var userId = HttpContext.Session.GetInt32("UserId");
        var user = await _db.Users.FirstAsync(u => u.Id == userId);

        // Take the first free unit of this equipment at the chosen location.
        var unit = await _db.EquipmentUnits
            .Where(u => u.EquipmentId == vm.EquipmentId
                        && u.Status == UnitStatus.Available
                        && u.CurrentLocationId == vm.PickupLocationId)
            .OrderBy(u => u.UnitNumber)
            .FirstOrDefaultAsync();

        if (unit == null)
        {
            ModelState.AddModelError(string.Empty,
                "No unit of this equipment is available at the selected location.");
            return await ReloadCreateViewAsync(vm);
        }

        // The day of renting and the return day are both charged.
        int days = (vm.PlannedReturnDate.Date - today).Days;
        decimal total = days * equipment.DailyRentalCost;

        if (user.Balance < total)
        {
            ModelState.AddModelError(string.Empty,
                $"Insufficient funds: the rental costs {total:0.00} ({days} day(s)) but your balance is {user.Balance:0.00}. " +
                "Ask an administrator to deposit money into your account.");
            return await ReloadCreateViewAsync(vm);
        }

        var rental = new Rental
        {
            UserId = user.Id,
            EquipmentUnit = unit,
            PickupLocationId = vm.PickupLocationId,
            StartDate = now,
            PlannedReturnDate = vm.PlannedReturnDate.Date,
            DailyRate = equipment.DailyRentalCost,
            TotalCost = total
        };

        user.Balance -= total;
        unit.Status = UnitStatus.Rented;
        unit.CurrentLocationId = null;

        _db.Rentals.Add(rental);
        _db.AccountTransactions.Add(new AccountTransaction
        {
            UserId = user.Id,
            Type = TransactionType.RentalPayment,
            Amount = -total,
            CreatedAt = now,
            Rental = rental
        });

        try
        {
            // One SaveChanges = one database transaction: balance, unit, rental and ledger entry
            // are saved together or not at all.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // The unit (someone else rented it) or the account balance changed in the meantime.
            _db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty,
                "The equipment or your account was changed by someone else while you were renting. Please try again.");
            return await ReloadCreateViewAsync(vm);
        }
        catch (DbUpdateException)
        {
            // Unique index: the unit already has an open rental.
            _db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty,
                "This unit was just rented by someone else. Please try again.");
            return await ReloadCreateViewAsync(vm);
        }

        TempData["Message"] = $"Reservation created. {total:0.00} was charged to your account.";
        return RedirectToAction(nameof(Details), new { id = rental.Id });
    }

    // ---------- Returning ----------

    // GET /Reservations/Return/5
    public async Task<IActionResult> Return(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var rental = await _db.Rentals
            .AsNoTracking()
            .Include(r => r.EquipmentUnit).ThenInclude(u => u.Equipment)
            .Include(r => r.PickupLocation)
            .FirstOrDefaultAsync(r => r.Id == id && (IsAdmin || r.UserId == CurrentUserId));

        if (rental == null)
        {
            return NotFound();
        }

        if (rental.ActualReturnDate != null)
        {
            TempData["Error"] = "This equipment has already been returned.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new ReturnReservationViewModel
        {
            Id = rental.Id,
            InventoryNumber = rental.EquipmentUnit.Equipment.InventoryNumber,
            Description = rental.EquipmentUnit.Equipment.Description,
            PickupLocationName = rental.PickupLocation.Name,
            ReturnLocationId = rental.PickupLocationId, // default: the same location
            RowVersion = rental.RowVersion,
            Locations = await LocationListAsync()
        };

        return View(vm);
    }

    // POST /Reservations/Return/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(ReturnReservationViewModel vm)
    {
        var rental = await _db.Rentals
            .Include(r => r.EquipmentUnit)
            .FirstOrDefaultAsync(r => r.Id == vm.Id && (IsAdmin || r.UserId == CurrentUserId));

        if (rental == null)
        {
            return NotFound();
        }

        if (rental.ActualReturnDate != null)
        {
            TempData["Error"] = "This equipment has already been returned.";
            return RedirectToAction(nameof(Details), new { id = vm.Id });
        }

        if (!await _db.RentalLocations.AnyAsync(l => l.Id == vm.ReturnLocationId))
        {
            ModelState.AddModelError(nameof(vm.ReturnLocationId), "Choose an existing return location.");
            vm.Locations = await LocationListAsync();
            return View(vm);
        }

        _db.Entry(rental).Property(r => r.RowVersion).OriginalValue = vm.RowVersion;

        rental.ReturnLocationId = vm.ReturnLocationId;
        rental.ActualReturnDate = DateTime.UtcNow;
        rental.EquipmentUnit.Status = UnitStatus.Available;
        rental.EquipmentUnit.CurrentLocationId = vm.ReturnLocationId;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This reservation was changed by someone else (for example returned by an administrator). Check its status.";
            return RedirectToAction(nameof(Details), new { id = vm.Id });
        }

        TempData["Message"] = "The equipment was returned.";
        return RedirectToAction(nameof(Details), new { id = vm.Id });
    }

    // ---------- Helpers ----------

    private static IQueryable<ReservationListItemViewModel> Project(IQueryable<Rental> query) =>
        query
            .OrderByDescending(r => r.StartDate)
            .Select(r => new ReservationListItemViewModel
            {
                Id = r.Id,
                InventoryNumber = r.EquipmentUnit.Equipment.InventoryNumber,
                Description = r.EquipmentUnit.Equipment.Description,
                UnitNumber = r.EquipmentUnit.UnitNumber,
                UserName = r.User.FirstName + " " + r.User.LastName,
                PickupLocationName = r.PickupLocation.Name,
                ReturnLocationName = r.ReturnLocation != null ? r.ReturnLocation.Name : null,
                StartDate = r.StartDate,
                PlannedReturnDate = r.PlannedReturnDate,
                ActualReturnDate = r.ActualReturnDate,
                DailyRate = r.DailyRate,
                TotalCost = r.TotalCost
            });

    /// <summary>
    /// Fills the display fields and the list of locations that currently have a free unit.
    /// Keeps the values the user already entered (selected location, return date).
    /// </summary>
    private async Task<CreateReservationViewModel?> BuildCreateViewModelAsync(
        int equipmentId, CreateReservationViewModel vm)
    {
        var equipment = await _db.Equipment.AsNoTracking().FirstOrDefaultAsync(e => e.Id == equipmentId);
        if (equipment == null)
        {
            return null;
        }

        vm.EquipmentId = equipment.Id;
        vm.InventoryNumber = equipment.InventoryNumber;
        vm.Description = equipment.Description;
        vm.DailyRentalCost = equipment.DailyRentalCost;
        vm.Balance = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == CurrentUserId)
            .Select(u => u.Balance)
            .FirstAsync();

        vm.Locations = await _db.EquipmentUnits
            .AsNoTracking()
            .Where(u => u.EquipmentId == equipmentId
                        && u.Status == UnitStatus.Available
                        && u.CurrentLocationId != null)
            .GroupBy(u => new
            {
                LocationId = u.CurrentLocationId!.Value,
                u.CurrentLocation!.Name,
                u.CurrentLocation.City
            })
            .OrderBy(g => g.Key.Name)
            .Select(g => new SelectListItem(
                g.Key.Name + ", " + g.Key.City + " (" + g.Count() + " available)",
                g.Key.LocationId.ToString()))
            .ToListAsync();

        return vm;
    }

    private async Task<IActionResult> ReloadCreateViewAsync(CreateReservationViewModel vm)
    {
        var rebuilt = await BuildCreateViewModelAsync(vm.EquipmentId, vm);
        if (rebuilt == null)
        {
            return NotFound();
        }

        return View(rebuilt);
    }

    private async Task<List<SelectListItem>> LocationListAsync() =>
        await _db.RentalLocations
            .AsNoTracking()
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem(l.Name + ", " + l.City, l.Id.ToString()))
            .ToListAsync();
}

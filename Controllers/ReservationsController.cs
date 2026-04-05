using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcMovie.Data;
using MvcMovie.Models;

namespace MvcMovie.Controllers
{
    public class ReservationsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ReservationsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int screeningId, int row, int seat)
        {

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["Error"] = "You must be logged in to make reservations.";
                return RedirectToAction("Login", "Account");
            }

            var screening = await _db.Screenings.Include(s => s.Cinema).FirstOrDefaultAsync(s => s.Id == screeningId);
            if (screening == null) return NotFound();
            if (row < 1 || row > screening.Cinema.Rows || seat < 1 || seat > screening.Cinema.SeatsPerRow)
            {
                TempData["Error"] = "Invalid seat.";
                return RedirectToAction("Seats", "Screenings", new { id = screeningId });
            }

            var existing = await _db.Reservations.FirstOrDefaultAsync(r => r.ScreeningId == screeningId && r.Row == row && r.Seat == seat);
            if (existing != null)
            {

                if (existing.UserId != userId)
                {
                    TempData["Error"] = "You can only release your own reservations.";
                    return RedirectToAction("Seats", "Screenings", new { id = screeningId });
                }
                
                _db.Reservations.Remove(existing);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Seat released successfully.";
                return RedirectToAction("Seats", "Screenings", new { id = screeningId });
            }

            var reservation = new Reservation { Screening = screening, ScreeningId = screeningId, Row = row, Seat = seat, UserId = userId.Value };
            _db.Reservations.Add(reservation);
            try
            {
                await _db.SaveChangesAsync();
                TempData["Success"] = "Seat reserved successfully.";
            }
            catch (DbUpdateException)
            {

                TempData["Error"] = "Seat already reserved by someone else.";
            }

            return RedirectToAction("Seats", "Screenings", new { id = screeningId });
        }

        public async Task<IActionResult> MyBookings()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var reservations = await _db.Reservations
                .Include(r => r.Screening)
                .ThenInclude(s => s.Cinema)
                .Where(r => r.UserId == userId)
                .OrderBy(r => r.Screening.StartTime)
                .ToListAsync();

            return View(reservations);
        }
    }
}
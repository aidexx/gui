using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcMovie.Data;
using MvcMovie.Models;

namespace MvcMovie.Controllers
{
    public class ScreeningsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ScreeningsController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var screenings = await _db.Screenings.Include(s => s.Cinema).ToListAsync();
            return View(screenings);
        }

        public async Task<IActionResult> Create()
        {

            if (HttpContext.Session.GetInt32("IsAdmin") != 1)
            {
                return Unauthorized();
            }
            ViewBag.Cinemas = await _db.Cinemas.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Screening s)
        {

            if (HttpContext.Session.GetInt32("IsAdmin") != 1)
            {
                return Unauthorized();
            }

            ModelState.Remove(nameof(Screening.Cinema));
            ModelState.Remove(nameof(Screening.Reservations));

            if (ModelState.IsValid)
            {

                var cinema = await _db.Cinemas.FindAsync(s.CinemaId);
                if (cinema == null)
                {
                    ModelState.AddModelError(nameof(s.CinemaId), "Invalid cinema selected.");
                    ViewBag.Cinemas = await _db.Cinemas.ToListAsync();
                    return View(s);
                }

                _db.Screenings.Add(s);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Screening created successfully.";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Cinemas = await _db.Cinemas.ToListAsync();
            return View(s);
        }

        public async Task<IActionResult> Delete(int id)
        {

            if (HttpContext.Session.GetInt32("IsAdmin") != 1)
            {
                return Unauthorized();
            }
            var screening = await _db.Screenings.Include(s => s.Cinema).FirstOrDefaultAsync(s => s.Id == id);
            if (screening == null) return NotFound();
            return View(screening);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {

            if (HttpContext.Session.GetInt32("IsAdmin") != 1)
            {
                return Unauthorized();
            }
            var screening = await _db.Screenings.FindAsync(id);
            if (screening == null) return NotFound();
            _db.Screenings.Remove(screening);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Screening deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Seats(int id)
        {
            var screening = await _db.Screenings.Include(s => s.Cinema).Include(s => s.Reservations).FirstOrDefaultAsync(s => s.Id == id);
            if (screening == null) return NotFound();
            var occupied = screening.Reservations.Select(r => $"{r.Row}-{r.Seat}").ToHashSet();
            
            var userId = HttpContext.Session.GetInt32("UserId");
            var myReservations = screening.Reservations.Where(r => r.UserId == userId).Select(r => $"{r.Row}-{r.Seat}").ToHashSet();

            ViewBag.Occupied = occupied;
            ViewBag.MyReservations = myReservations;
            return View(screening);
        }
    }
}
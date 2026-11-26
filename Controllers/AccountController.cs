using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcRental.Data;
using BCrypt.Net;
using MvcRental.Models.Account;

namespace MvcRental.Controllers
{
    public class AccountController : Controller
    {
        private readonly RentalDbContext _db;

        public AccountController(RentalDbContext db)
        {
            _db = db;
        }

        private string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        private bool VerifyPassword(string password, string hash)
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }

        public IActionResult Register()
        {
            return View();
        }

        public async Task<IActionResult> Users()
        {
            if (HttpContext.Session.GetInt32("IsAdmin") != 1)
            {
                return Unauthorized();
            }
            var users = await _db.Users.ToListAsync();
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(ApplicationUser user)
        {
            if (ModelState.IsValid)
            {

                if (await _db.Users.AnyAsync(u => u.PhoneNumber == user.PhoneNumber))
                {
                    ViewBag.Error = "A user with this phone number already exists.";
                    return View(user);
                }

                user.Password = HashPassword(user.Password);

                _db.Users.Add(user);
                await _db.SaveChangesAsync();

                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");

                if (user.IsAdmin)
                {
                    HttpContext.Session.SetInt32("IsAdmin", 1);
                }

                TempData["Success"] = "Account created successfully! Welcome!";
                return RedirectToAction("Home", "Index");
            }

            ViewBag.Error = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return View(user);
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string phoneNumber, string password)
        {
            if (string.IsNullOrEmpty(phoneNumber) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Please enter both phone number and password.";
                return View();
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);

            if (user != null && VerifyPassword(password, user.Password))
            {
                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");

                if (user.IsAdmin)
                {
                    HttpContext.Session.SetInt32("IsAdmin", 1);
                }
                else
                {
                    HttpContext.Session.Remove("IsAdmin");
                }

                TempData["Success"] = $"Welcome back, {user.FirstName}!";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Invalid phone number or password.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var currentUserId = HttpContext.Session.GetInt32("UserId");
            var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

            if (currentUserId != id && !isAdmin)
            {
                return Unauthorized();
            }

            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            var viewModel = new ApplicationUser
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                Balance = user.Balance,
                Password = "",
                RowVersion = user.RowVersion
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, byte[] rowVersion, string? newPassword)
        {
            var currentUserId = HttpContext.Session.GetInt32("UserId");
            var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

            if (currentUserId != id && !isAdmin)
            {
                return Unauthorized();
            }

            var userToUpdate = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (userToUpdate == null) return NotFound();

            userToUpdate.FirstName = Request.Form["FirstName"]!;
            userToUpdate.LastName = Request.Form["LastName"]!;
            decimal.TryParse(Request.Form["Balance"]!, out decimal balance);
            if(balance != userToUpdate.Balance)
            {
                if (isAdmin)
                {
                    userToUpdate.Balance = balance;
                }
                else
                {
                    ViewBag.Error = "Balance is managed by admins.";
                    return View(userToUpdate);
                }
            }

            //userToUpdate.Balance = Request.Form["LastName"]!; decimal.TryParse(Request.Form["LastName"]!.ToArray(), out userToUpdate.Balance);
            userToUpdate.PhoneNumber = Request.Form["PhoneNumber"]!;

            if (string.IsNullOrWhiteSpace(userToUpdate.FirstName) || string.IsNullOrWhiteSpace(userToUpdate.LastName) || string.IsNullOrWhiteSpace(userToUpdate.PhoneNumber))
            {
                ViewBag.Error = "Please fill in all required fields.";
                return View(userToUpdate);
            }

            try
            {

                    if (!string.IsNullOrEmpty(newPassword))
                    {
                        if (newPassword.Length < 6)
                        {
                            ViewBag.Error = "Password must be at least 6 characters.";
                            return View(userToUpdate);
                        }
                        userToUpdate.Password = HashPassword(newPassword);
                    }

                    var existingUser = await _db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == userToUpdate.PhoneNumber && u.Id != id);
                    if (existingUser != null)
                    {
                        ViewBag.Error = "This phone number is already in use by another user.";
                        return View(userToUpdate);
                    }

                    _db.Entry(userToUpdate).Property("RowVersion").OriginalValue = rowVersion;
                    await _db.SaveChangesAsync();

                    if (currentUserId == id)
                    {
                        HttpContext.Session.SetString("UserName", $"{userToUpdate.FirstName} {userToUpdate.LastName}");
                    }

                    ViewBag.Success = "Profile updated successfully!";
                    return View(userToUpdate);
            }
                catch (DbUpdateConcurrencyException ex)
                {

                    var entry = ex.Entries.Single();
                    entry.Reload();
                    ViewBag.Error = "The record was modified by another user. Please review the changes and try again.";
                    return View(userToUpdate);
                }
        }

        public async Task<IActionResult> Delete(int id)
        {
            var currentUserId = HttpContext.Session.GetInt32("UserId");
            var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

            if (currentUserId != id && !isAdmin)
            {
                return Unauthorized();
            }

            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();
            if (user.IsAdmin)
            {
                TempData["Error"] = "Cannot delete the admin account.";
                return RedirectToAction("Users");
            }
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var currentUserId = HttpContext.Session.GetInt32("UserId");
            var isAdmin = HttpContext.Session.GetInt32("IsAdmin") == 1;

            if (currentUserId != id && !isAdmin)
            {
                return Unauthorized();
            }

            if (id == 1)
            {
                TempData["Error"] = "Cannot delete the admin account.";
                return RedirectToAction("Edit", new { id });
            }

            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();

            if (currentUserId == id)
            {
                HttpContext.Session.Clear();
                TempData["Success"] = "Account deleted successfully.";
                return RedirectToAction("Index", "Home");
            }

            TempData["Success"] = "User account deleted.";
            return RedirectToAction("Index", "Home");
        }
    }
}


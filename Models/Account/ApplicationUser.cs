using Microsoft.AspNetCore.Identity;
using MvcRental.Models.Rentals;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MvcRental.Models.Account
{
    public class ApplicationUser
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [StringLength(100)]
        public required string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(100)]
        public required string LastName { get; set; }

        [Required(ErrorMessage = "Phone number is required")]
        [StringLength(20)]
        [Phone(ErrorMessage = "Please enter a valid phone number")]
        public required string PhoneNumber { get; set; }

        public decimal Balance { get; set; }
        public bool IsAdmin { get; set; } = false;

        [Required(ErrorMessage = "Password is required")]

        [StringLength(255, ErrorMessage = "Password hash exceeds maximum length")]
        public required string Password { get; set; }

        [Timestamp]
        public byte[]? RowVersion { get; set; } = Array.Empty<byte>();

        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
        public ICollection<AccountTransaction> Transactions { get; set; } = new List<AccountTransaction>();
    }

    public class ApplicationUser2 : IdentityUser
    {
        [Required, StringLength(50)]
        public string FirstName { get; set; } = null!;

        [Required, StringLength(50)]
        public string LastName { get; set; } = null!;

        /// <summary>Money available on the user's account; rent is paid from it.</summary>
        public decimal Balance { get; set; }

        /// <summary>Optimistic concurrency token (several administrators may edit the same user/account).</summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
        public ICollection<AccountTransaction> Transactions { get; set; } = new List<AccountTransaction>();
    }
}
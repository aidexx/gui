using MvcRental.Models.Account;
using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Rentals
{
    public class AccountTransaction
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        public TransactionType Type { get; set; }

        /// <summary>Signed amount: positive adds money to the account, negative takes it.</summary>
        public decimal Amount { get; set; }

        public DateTime CreatedAt { get; set; }

        /// <summary>Administrator acting as cashier (null for automatic rental payments).</summary>
        public int? PerformedByAdminId { get; set; }

        /// <summary>Rentals this transaction belongs to, if any.</summary>
        public int? RentalId { get; set; }

        public ApplicationUser User { get; set; } = null!;
        public ApplicationUser? PerformedByAdmin { get; set; }
        public Rental? Rental { get; set; }
    }
}

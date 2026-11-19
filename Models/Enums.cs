namespace MvcRental.Models
{
    public static class AppRoles
    {
        public const string Administrator = "Administrator";
        public const string User = "User";
    }


    public enum UnitStatus
    {
        Available,   // at a location, can be rented
        Rented,      // currently with a user (CurrentLocationId is null)
        Withdrawn    // no longer offered (damaged, sold, ...)
    }

    public enum TransactionType
    {
        Deposit,        // cashier (administrator) deposits money into the account, Amount > 0
        RentalPayment,  // rent paid from the account, Amount < 0
        Refund          // money returned to the account, Amount > 0
    }
}

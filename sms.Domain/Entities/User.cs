using System;

namespace sms.Domain.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }  // Plain text password (not recommended for production!)
        public string? PhoneNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }

        public string UtrNumber { get; set; }
        public string PaymentStatus { get; set; } // PENDING, COMPLETED, FAILED
        public DateTime? PaymentDate { get; set; }
        public decimal? PaymentAmount { get; set; }
    }
}
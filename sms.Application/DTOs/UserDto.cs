using System.ComponentModel.DataAnnotations;

namespace sms.Application.DTOs
{
  

    public class UserResponseDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string MobileNumber { get; set; }
        public string UserType { get; set; }
        public DateTime RegisteredAt { get; set; }
        public string RegistrationNumber { get; set; }
        public string PaymentStatus { get; set; }
        public string Message { get; set; }
        public string Relation { get; set; }
        public string Nominee { get; set; }

        // Optional: Include reference info if needed
        public string ReferenceCode { get; set; }
        public string ReferenceRankName { get; set; }
    }
}

public class LoginDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; }
}

public class UserResponseDto
{
    // ── Core identity ─────────────────────────────────────────────────────
    public int Id { get; set; }
    public int nId { get; set; }   // used by login response
    public string? Title { get; set; }
    public string? FullName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FatherName { get; set; }
    public string? HusbandName { get; set; }

    // ── Contact ───────────────────────────────────────────────────────────
    public string? Email { get; set; }
    public string? Email1 { get; set; }   // used by login response
    public string? MobileNumber { get; set; }
    public string? PhoneNumber { get; set; }   // used by login response

    // ── Registration ──────────────────────────────────────────────────────
    public string? UserType { get; set; }
    public string? RegistrationNo { get; set; }   // OurCode — SMS-202504-0001 (Tab 1)
    public string? RegistrationNumber { get; set; }   // Internal SMSF/M/202504/0001

    /// <summary>
    /// Confirmation Number shown on the Payment tab (Tab 2).
    /// Format: CONF-202504-0001 — different series from RegistrationNo.
    /// Generated AFTER Register is clicked, returned here so the
    /// Angular component stores it in confirmationNumber property.
    /// </summary>
    public string? ConfirmationNumber { get; set; }

    // ── Reference ─────────────────────────────────────────────────────────
    public string? ReferenceCode { get; set; }
    public string? ReferenceName { get; set; }

    // ── Payment ───────────────────────────────────────────────────────────
    public string? PaymentStatus { get; set; }

    // ── Status ────────────────────────────────────────────────────────────
    public bool IsActive { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime CreatedAt { get; set; }   // used by login response
    public string? Message { get; set; }
}

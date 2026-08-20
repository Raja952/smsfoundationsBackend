using System;
using System.ComponentModel.DataAnnotations;

namespace sms.Application.DTOs
{
    public class RegisterUserDto
    {
        // ── User Type ─────────────────────────────────────────────────────────
        [Required(ErrorMessage = "User type is required")]
        [RegularExpression("^(Worker|Member)$",
            ErrorMessage = "User type must be 'Worker' or 'Member'")]
        public string UserType { get; set; }

        // ── Title ─────────────────────────────────────────────────────────────
        [Required(ErrorMessage = "Title is required")]
        [RegularExpression("^(Mr|Miss|Mrs)$",
            ErrorMessage = "Title must be 'Mr', 'Miss', or 'Mrs'")]
        public string Title { get; set; }

        // ── Personal Information ──────────────────────────────────────────────
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(50, MinimumLength = 2,
            ErrorMessage = "Full name must be between 2 and 50 characters")]
        public string FullName { get; set; }

        /// <summary>Required when Title is "Mr" or "Miss". Null for Mrs.</summary>
        [StringLength(50, ErrorMessage = "Father name cannot exceed 50 characters")]
        public string? FatherName { get; set; }

        /// <summary>Required when Title is "Mrs". Null for Mr/Miss.</summary>
        [StringLength(50, ErrorMessage = "Husband name cannot exceed 50 characters")]
        public string? HusbandName { get; set; }

        // ── Nominee ───────────────────────────────────────────────────────────
        [Required(ErrorMessage = "Nominee name is required")]
        [StringLength(50, ErrorMessage = "Nominee name cannot exceed 50 characters")]
        public string Relation { get; set; }   // Nominee person's name

        [Required(ErrorMessage = "Relation is required")]
        [StringLength(50, ErrorMessage = "Relation cannot exceed 50 characters")]
        public string Nominee { get; set; }    // Relation dropdown value

        // ── Contact & Identity ────────────────────────────────────────────────
        [Required(ErrorMessage = "Date of birth is required")]
        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Mobile number is required")]
        [RegularExpression(@"^[0-9]{10}$",
            ErrorMessage = "Mobile number must be 10 digits")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Aadhaar number is required")]
        [RegularExpression(@"^[0-9]{12}$",
            ErrorMessage = "Aadhaar number must be 12 digits")]
        public string AadhaarNumber { get; set; }

        [RegularExpression(@"^[A-Z]{5}[0-9]{4}[A-Z]{1}$",
            ErrorMessage = "Invalid PAN format (e.g. ABCDE1234F)")]
        public string? PanNumber { get; set; }

        [Required(ErrorMessage = "Account number is required")]
        [StringLength(20, MinimumLength = 9,
            ErrorMessage = "Account number must be between 9 and 20 digits")]
        public string AccountNumber { get; set; }

        [Required(ErrorMessage = "Address is required")]
        [StringLength(500, ErrorMessage = "Address cannot exceed 500 characters")]
        public string Address { get; set; }

        // ── Worker-only Fields ────────────────────────────────────────────────
        // No [Required] here — backend validates these for Worker via AuthService
        public string? Skill { get; set; }
        public string? WorkArea { get; set; }
        public string? Experience { get; set; }
        public string? Availability { get; set; }

        // ── Member-only Field ─────────────────────────────────────────────────
        // No [Required] here — backend validates for Member via AuthService
        public string? Designation { get; set; }

        // ── Code Fields ───────────────────────────────────────────────────────

        /// <summary>
        /// MEMBER: OurCode from page load (e.g. SMS-202504-0001).
        ///         Stored in RegistrationNo column.
        /// WORKER: SelfCode (WRK-001) is sent here too (frontend maps selfCode → registrationNo).
        ///         No [Required] — backend resolves from SelfCode for Worker.
        /// </summary>
        [StringLength(50, ErrorMessage = "Registration number cannot exceed 50 characters")]
        public string? RegistrationNo { get; set; }

        /// <summary>
        /// WORKER: Auto-generated self code (e.g. WRK-001) from page load.
        ///         Backend uses this as RegistrationNo if RegistrationNo is null.
        /// MEMBER: null.
        /// </summary>
        [StringLength(50, ErrorMessage = "Self code cannot exceed 50 characters")]
        public string? SelfCode { get; set; }

        /// <summary>
        /// WORKER: Worker's own rank name (e.g. "Field Agent").
        ///         Stored as ReferenceName in DB.
        /// MEMBER: null.
        /// </summary>
        [StringLength(50, ErrorMessage = "Self rank name cannot exceed 50 characters")]
        public string? SelfRankName { get; set; }

        /// <summary>
        /// WORKER: Referrer's rank name (e.g. "Senior Agent"). Informational.
        /// MEMBER: null.
        /// </summary>
        [StringLength(50, ErrorMessage = "Reference rank name cannot exceed 50 characters")]
        public string? ReferenceRankName { get; set; }

        /// <summary>
        /// MEMBER: Required. Referrer's full name.
        ///         Stored as ReferenceName in DB.
        /// WORKER: null — not required (SelfRankName fills ReferenceName instead).
        /// No [Required] — backend validates conditionally per UserType.
        /// </summary>
        [StringLength(50, ErrorMessage = "Reference name cannot exceed 50 characters")]
        public string? ReferenceName { get; set; }

        /// <summary>Required for both Member and Worker.</summary>
        [StringLength(50, ErrorMessage = "Reference code cannot exceed 50 characters")]
        public string? ReferenceCode { get; set; }

        // ── Payment ───────────────────────────────────────────────────────────

        /// <summary>
        /// Always "PENDING" at registration.
        /// Updated to actual UTR after payment confirmation.
        /// No [Required] — backend always sets this to "PENDING" regardless.
        /// </summary>
        [StringLength(100, ErrorMessage = "UTR number cannot exceed 100 characters")]
        public string? UTRNumber { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        [Range(1, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "You must accept the terms and conditions")]
        [Range(typeof(bool), "true", "true",
            ErrorMessage = "You must accept the terms and conditions")]
        public bool TermsAccepted { get; set; }

        public string? PhotoBase64 { get; set; }
        public string? PhotoFileName { get; set; }
        public string? PhotoMimeType { get; set; }
    }


    // ── Custom Validation Attributes ─────────────────────────────────────────

    /// <summary>
    /// Marks a field required when Title matches one of the given values.
    /// Usage: [RequiredIfTitle("Mrs")] on HusbandName
    /// </summary>
    public class RequiredIfTitleAttribute : ValidationAttribute
    {
        private readonly string _titleValue;

        public RequiredIfTitleAttribute(string titleValue)
        {
            _titleValue = titleValue;
        }

        protected override ValidationResult IsValid(object value, ValidationContext ctx)
        {
            var instance = ctx.ObjectInstance;
            var titleProp = instance.GetType().GetProperty("Title");
            if (titleProp == null)
                return new ValidationResult("Title property not found");

            var title = titleProp.GetValue(instance) as string;

            if (title == _titleValue &&
                (value == null || string.IsNullOrWhiteSpace(value.ToString())))
            {
                return new ValidationResult(
                    ErrorMessage ?? $"{ctx.DisplayName} is required when title is {_titleValue}");
            }

            return ValidationResult.Success;
        }
    }

    /// <summary>
    /// Marks a field required when another property equals a given value.
    /// Usage: [RequiredIf("UserType", "Worker")] on Skill
    /// NOTE: Removed from Worker/Member fields — AuthService handles this
    /// conditionally to avoid model validation errors for the wrong user type.
    /// </summary>
    public class RequiredIfAttribute : RequiredAttribute
    {
        private string PropertyName { get; set; }
        private object DesiredValue { get; set; }

        public RequiredIfAttribute(string propertyName, object desiredValue)
        {
            PropertyName = propertyName;
            DesiredValue = desiredValue;
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            var instance = context.ObjectInstance;
            var type = instance.GetType();
            var propertyValue = type.GetProperty(PropertyName)?.GetValue(instance, null);

            if (propertyValue?.ToString() == DesiredValue.ToString() && value == null)
            {
                return new ValidationResult(
                    ErrorMessage ?? $"{context.DisplayName} is required");
            }

            return ValidationResult.Success;
        }
    }
}


// ── Supporting DTOs ───────────────────────────────────────────────────────────

/// <summary>UTR payment confirmation payload from frontend.</summary>
public class UpdateUtrDto
{
    /// <summary>
    /// The RegistrationNo value (OurCode for Member / SelfCode for Worker).
    /// Used to find the row in the Registrations table.
    /// </summary>
    public string RegistrationNumber { get; set; } = string.Empty;
    public string UtrNumber { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
}

public class CheckExistingDto
{
    public bool EmailExists { get; set; }
    public bool AadhaarExists { get; set; }
    public bool UTRExists { get; set; }
    public string Message { get; set; }
}

public class VerifyPaymentDto
{
    [Required]
    public string UTRNumber { get; set; }

    [Required]
    public string Status { get; set; }   // "Verified" or "Rejected"

    public string? Remarks { get; set; }
}

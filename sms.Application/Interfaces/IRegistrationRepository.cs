using sms.Application.DTOs;
using sms.Domain.Entities;

public interface IRegistrationRepository
{
    // ── Existence checks ─────────────────────────────────────────────────────
    //Task<bool> EmailExistsAsync(string email);
    Task<bool> MobileExistsAsync(string mobile);
    Task<bool> AadhaarExistsAsync(string aadhaar);
    Task<bool> UTRExistsAsync(string utr);
    Task<(bool EmailExists, bool MobileExists, bool AadhaarExists, bool UTRExists)>
        CheckExistenceAsync(string? email = null, string? mobile = null,
                            string? aadhaar = null, string? utr = null);

    // ── Registration number (internal SMSF/M/YYYYMM/NNNN series) ────────────
    Task<int> GetLastRegistrationNumberAsync(string prefix, int year, string month);

    // ── CRUD ─────────────────────────────────────────────────────────────────
    Task<Registration> CreateAsync(Registration registration);
    Task<Registration?> GetByIdAsync(int id);
    Task<IEnumerable<Registration>> GetAllAsync(string? userType = null, string? status = null);

    // ── Payment status ───────────────────────────────────────────────────────
    Task<bool> UpdatePaymentStatusAsync(int id, string status, string? verifiedBy = null);

    // ── Code generation ──────────────────────────────────────────────────────

    /// <summary>Member page-load registration number — SMS-202504-0001</summary>
    Task<string> GenerateOurCodeAsync();

    /// <summary>Worker page-load self code — WRK-001</summary>
    Task<string> GenerateSelfCodeAsync();

    /// <summary>
    /// Confirmation number generated AFTER register button is clicked — CONF-202504-0001.
    /// Separate series from OurCode / SelfCode.
    /// </summary>
    Task<string> GenerateConfirmationNumberAsync();

    /// <summary>Saves the generated confirmation number against a registration row.</summary>
    Task<bool> SetConfirmationNumberAsync(string registrationNo, string confirmationNumber);

    // ── Lookup & update ──────────────────────────────────────────────────────
    Task<Registration> GetByRegistrationNumberAsync(string registrationNumber);
    Task<bool> UpdatePaymentWithUTRAsync(string registrationNumber, string utrNumber, decimal amount);

    // ── Email tracking ───────────────────────────────────────────────────────
    Task MarkEmailSentAsync(string registrationNumber);

    // ── Admin ────────────────────────────────────────────────────────────────
    Task<List<Registration>> GetAllRegistrationsAsync();


    /// <summary>Generates a unique GUID approval token and saves it to the DB row.</summary>
    Task<string> GenerateApprovalTokenAsync(string registrationNo);

    /// <summary>
    /// Approves payment by token. Returns (Success, Message, RegistrationNo, FullName, UserType).
    /// </summary>
    Task<(bool Success, string Message, string RegistrationNo, string FullName, string UserType)>
        ApprovePaymentByTokenAsync(string token, string approvedBy = "Admin");


    /// <summary>Approve directly by RegistrationNo (dashboard, no token needed).</summary>
    Task<ApproveResultDto> ApproveByRegistrationNoAsync(string registrationNo, string approvedBy = "Admin");

    /// <summary>Update editable fields of a registration.</summary>
    Task<bool> UpdateRegistrationAsync(UpdateRegistrationDto dto);

    /// <summary>Soft-delete a registration (sets IsActive = 0).</summary>
    Task<bool> DeleteRegistrationAsync(string registrationNo);

    Task SaveUserPasswordAsync(string registrationNo, string password);

    Task<Registration?> ValidateRegistrationUserAsync(string email, string password);

}

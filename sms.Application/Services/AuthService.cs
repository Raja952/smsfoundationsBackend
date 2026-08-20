using sms.Application.DTOs;
using sms.Application.Interfaces;
using sms.Domain.Entities;


namespace sms.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IEmailService _emailService;

        private readonly IGoogleDriveService _driveService;   // ← ADD THIS
        private readonly ICloudinaryService _cloudinaryService;


        public AuthService(
            IUserRepository userRepository,
            IRegistrationRepository registrationRepository,
            IEmailService emailService, 
            IGoogleDriveService driveService,
            ICloudinaryService cloudinaryService)
        {
            _userRepository = userRepository;
            _registrationRepository = registrationRepository;
            _emailService = emailService;
            _driveService = driveService;
            _cloudinaryService = cloudinaryService;
        }

        // ═══════════════════════════════════════════════════════════════
        // REGISTER
        // Member: registrationNo = OurCode (SMS-202504-0001) from page load
        // Worker: registrationNo = SelfCode (WRK-001) from page load
        //         referenceName is NOT required for Worker
        // ═══════════════════════════════════════════════════════════════
        public async Task<UserResponseDto> RegisterAsync(RegisterUserDto registerDto)
        {
            // ── 1. Validate title & parent name ──────────────────────────
            if (string.IsNullOrEmpty(registerDto.Title))
                throw new Exception("Title is required");

            if ((registerDto.Title == "Mr" || registerDto.Title == "Miss")
                && string.IsNullOrWhiteSpace(registerDto.FatherName))
                throw new Exception($"Father name is required when title is {registerDto.Title}");

            if (registerDto.Title == "Mrs"
                && string.IsNullOrWhiteSpace(registerDto.HusbandName))
                throw new Exception("Husband name is required when title is Mrs");

            // ── 2. Resolve the RegistrationNo to store in DB ──────────────
            // Member → OurCode  (e.g. SMS-202504-0001) sent in registrationNo
            // Worker → SelfCode (e.g. WRK-001)         sent in selfCode
            var isWorker = registerDto.UserType?.ToLower() == "worker";

            var registrationNoToSave = isWorker
                ? registerDto.SelfCode?.Trim()          // Worker: use SelfCode as the DB key
                : registerDto.RegistrationNo?.Trim();   // Member: use OurCode

            if (string.IsNullOrWhiteSpace(registrationNoToSave))
                throw new Exception(isWorker
                    ? "Self code is required for worker registration"
                    : "Registration number is required for member registration");

            // ── 3. Validate referenceName — required for Member only ──────
            if (!isWorker && string.IsNullOrWhiteSpace(registerDto.ReferenceName))
                throw new Exception("Reference name is required");

            // ── 4. Generate internal SMSF/M/YYYYMM/NNNN number ───────────
            var registrationNumber = await RegistrationNumberGenerator
                .GenerateRegistrationNumber(registerDto.UserType, _registrationRepository);

            // ── 5. Upload photo to Google Drive ───────────────────────────────
            string? photoUrl = null;

            if (!string.IsNullOrWhiteSpace(registerDto.PhotoBase64))
            {
                try
                {
                    var safeRegNo = (registerDto.RegistrationNo ?? "UNKNOWN").Replace("/", "-");
                    var ext = registerDto.PhotoMimeType == "image/png" ? "png" : "jpg";
                    var driveFileName = $"{safeRegNo}_{registerDto.FullName?.Replace(" ", "_")}_{DateTime.UtcNow:yyyyMMdd}.{ext}";

                    photoUrl = await _driveService.UploadPhotoAsync(
                        registerDto.PhotoBase64,
                        driveFileName,
                        registerDto.PhotoMimeType ?? "image/jpeg"
                    );
                }
                catch (Exception ex)
                {
                    // Log but don't block registration
                    Console.WriteLine($"Photo upload failed: {ex.Message}");
                }
            }


            // Change the upload call
            if (!string.IsNullOrWhiteSpace(registerDto.PhotoBase64))
            {
                try
                {
                    var safeRegNo = (registerDto.RegistrationNo ?? "UNKNOWN").Replace("/", "-");
                    var ext = registerDto.PhotoMimeType == "image/png" ? "png" : "jpg";
                    var fileName = $"{safeRegNo}_{registerDto.FullName?.Replace(" ", "_")}_{DateTime.UtcNow:yyyyMMdd}.{ext}";

                    photoUrl = await _cloudinaryService.UploadPhotoAsync(
                        registerDto.PhotoBase64,
                        fileName,
                        registerDto.PhotoMimeType ?? "image/jpeg"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Photo upload failed: {ex.Message}");
                    // Don't block registration
                }
            }

            // ── 5. Map DTO → Entity ───────────────────────────────────────
            var registration = new Registration
            {
                UserType = registerDto.UserType,
                RegistrationNo = registrationNoToSave,   // OurCode or SelfCode

                Title = registerDto.Title,
                FullName = registerDto.FullName,
                FatherName = (registerDto.Title == "Mr" || registerDto.Title == "Miss")
                                  ? registerDto.FatherName
                                  : null,
                HusbandName = registerDto.Title == "Mrs"
                                  ? registerDto.HusbandName
                                  : null,

                Relation = registerDto.Relation,
                Nominee = registerDto.Nominee,

                DateOfBirth = registerDto.DateOfBirth,
                MobileNumber = registerDto.MobileNumber,
                Email = registerDto.Email,
                AadhaarNumber = registerDto.AadhaarNumber,
                PanNumber = registerDto.PanNumber,
                AccountNumber = registerDto.AccountNumber,
                Address = registerDto.Address,

                // Worker fields
                Skill = registerDto.Skill,
                WorkArea = registerDto.WorkArea,
                Experience = registerDto.Experience,
                Availability = registerDto.Availability,

                // Member-only field
                Designation = registerDto.Designation,

                // Reference fields
                // Worker: referenceCode required, referenceName = selfRankName or null
                // Member: both referenceCode and referenceName required
                ReferenceCode = registerDto.ReferenceCode?.Trim(),
                ReferenceName = isWorker
                    ? (registerDto.SelfRankName?.Trim() ?? string.Empty)
                    : registerDto.ReferenceName?.Trim(),

                // Always PENDING until UTR is confirmed
                UTRNumber = "PENDING",
                Amount = registerDto.Amount,
                PaymentStatus = "Pending",
                TermsAccepted = registerDto.TermsAccepted,
                RegisteredAt = DateTime.UtcNow,
                IsActive = true,
                PhotoUrl = photoUrl    // ← ADD THIS
            };

            // ── 6. Save to DB ─────────────────────────────────────────────
            var result = await _registrationRepository.CreateAsync(registration);

            // ── 7. Generate CONF-YYYYMM-NNNN (shown on Payment tab) ───────
            var confirmationNumber = await _registrationRepository.GenerateConfirmationNumberAsync();

            // ── 8. Save confirmation number using the resolved RegistrationNo
            await _registrationRepository.SetConfirmationNumberAsync(
                registrationNoToSave, confirmationNumber);

            // ── 9. Return — NO EMAIL ──────────────────────────────────────
            return new UserResponseDto
            {
                Id = result.Id,
                Title = result.Title,
                FullName = result.FullName,
                FatherName = result.FatherName,
                HusbandName = result.HusbandName,
                Email = result.Email,
                MobileNumber = result.MobileNumber,
                UserType = result.UserType,
                RegisteredAt = result.RegisteredAt,
                RegistrationNumber = registrationNumber,      // SMSF/M/202504/0001 (internal)
                ConfirmationNumber = confirmationNumber,      // CONF-202504-0001 (Payment tab)
                PaymentStatus = result.PaymentStatus,
                RegistrationNo = registrationNoToSave,   // SMS-202504-0001 or WRK-001
                ReferenceCode = result.ReferenceCode,
                ReferenceName = result.ReferenceName,
                Message = "Registration saved! Please complete payment to activate your account."
            };
        }

        // ═══════════════════════════════════════════════════════════════
        // UPDATE UTR  (Tab 2 → Tab 3)
        // For Worker: registrationNumber sent from frontend = SelfCode (WRK-001)
        // For Member: registrationNumber sent from frontend = OurCode  (SMS-202504-0001)
        // Both are stored in the RegistrationNo column — lookup works the same way.
        // ═══════════════════════════════════════════════════════════════
        public async Task<UpdateUtrResponseDto> UpdateUtrAsync(UpdateUtrDto updateUtrDto)
        {
            // 1. Validate
            if (string.IsNullOrWhiteSpace(updateUtrDto.RegistrationNumber))
                throw new Exception("Registration number is required");

            if (string.IsNullOrWhiteSpace(updateUtrDto.UtrNumber))
                throw new Exception("UTR number is required");

            var registrationNo = updateUtrDto.RegistrationNumber.Trim();
            var utrNumber = updateUtrDto.UtrNumber.Trim();

            // 2. Look up by RegistrationNo column
            var registration = await _registrationRepository
                .GetByRegistrationNumberAsync(registrationNo);

            if (registration == null)
                throw new Exception(
                    $"Registration not found for: '{registrationNo}'. " +
                    "Ensure this matches the RegistrationNo column in the database.");

            // 3. Determine amount
            decimal amount = updateUtrDto.Amount
                ?? (registration.UserType == "Worker" ? 1200 : 200);

            // 4. Update UTR + payment status
            var isUpdated = await _registrationRepository.UpdatePaymentWithUTRAsync(
                registrationNo, utrNumber, amount);

            if (!isUpdated)
                throw new Exception(
                    "Failed to update payment details. " +
                    "The stored procedure returned 0 rows affected.");

            // 5. Fetch fresh record
            var updated = await _registrationRepository
                .GetByRegistrationNumberAsync(registrationNo);

            if (updated == null)
                throw new Exception("Could not retrieve updated registration details.");

            // 6. Return
            return new UpdateUtrResponseDto
            {
                RegistrationNumber = updated.RegistrationNo,
                UtrNumber = updated.UTRNumber,
                PaymentStatus = updated.PaymentStatus,
                PaymentDate = updated.PaymentDate ?? DateTime.UtcNow,
                PaymentAmount = updated.PaymentAmount ?? amount,
                SelfCode = updated.RegistrationNo,
                FullName = updated.FullName,
                Email = updated.Email,
                MobileNumber = updated.MobileNumber,
                Message = "Payment confirmed successfully!"
            };
        }

        // ═══════════════════════════════════════════════════════════════
        // SEND PAYMENT CONFIRMATION EMAIL
        // Called by AuthController ONLY after UTR is confirmed.
        // ═══════════════════════════════════════════════════════════════
        public async Task SendPaymentConfirmationEmailAsync(string registrationNumber)
        {
            var reg = await _registrationRepository
                .GetByRegistrationNumberAsync(registrationNumber.Trim());

            if (reg == null)
                throw new Exception($"Registration '{registrationNumber}' not found for email");

            var isWorker = reg.UserType?.ToLower() == "worker";

            // 1. Generate a unique one-time approval token and save to DB
            var approvalToken = await _registrationRepository
                .GenerateApprovalTokenAsync(registrationNumber.Trim());

            // 2. Send email with Approve button embedded
            await _emailService.SendPaymentConfirmationAsync(
                //to: reg.Email,
                to: "sunilkumarjvm1982@gmail.com",
                fullName: reg.FullName,
                registrationNumber: reg.RegistrationNo,
                utrNumber: reg.UTRNumber,
                amount: reg.PaymentAmount ?? (isWorker ? 1200 : 200),
                userType: reg.UserType ?? "Member",
                approvalToken: approvalToken
            );

            // 3. Mark email sent
            await _registrationRepository.MarkEmailSentAsync(registrationNumber.Trim());
        }


        public async Task<(bool Success, string Message, string RegistrationNo, string FullName, string UserType)>ApprovePaymentAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return (false, "Approval token is required.", string.Empty, string.Empty, string.Empty);

            var result = await _registrationRepository
                .ApprovePaymentByTokenAsync(token.Trim(), "Admin");

            return result;
        }

        // ═══════════════════════════════════════════════════════════════
        // LOGIN
        // ═══════════════════════════════════════════════════════════════


        public async Task<UserResponseDto> LoginAsync(LoginDto loginDto)
        {
            if (string.IsNullOrWhiteSpace(loginDto.Email) ||
                string.IsNullOrWhiteSpace(loginDto.Password))
                throw new Exception("Email and password are required");

            var email = loginDto.Email.Trim().ToLower();
            var password = loginDto.Password.Trim();

            // ── 1. Try Users table — Admin login ─────────────────────
            var adminUser = await _userRepository.ValidateUserAsync(email, password);

            if (adminUser != null)
            {
                return new UserResponseDto
                {
                    Id = adminUser.Id,
                    FullName = adminUser.FullName,
                    Email = adminUser.Email,
                    MobileNumber = adminUser.MobileNumber,
                    UserType = adminUser.UserType,           // ← role returned to Angular
                    RegistrationNo = adminUser.RegistrationNo,
                    PaymentStatus = "Approved",
                    RegisteredAt = adminUser.RegisteredAt,
                    IsActive = adminUser.IsActive,
                    Message = "Login successful"
                };
            }

            // ── 2. Try Registrations table — Member / Worker login ───
            var registration = await _registrationRepository
                .ValidateRegistrationUserAsync(email, password);

            if (registration != null)
            {
                return new UserResponseDto
                {
                    Id = registration.Id,
                    FullName = registration.FullName,
                    Email = registration.Email,
                    MobileNumber = registration.MobileNumber,
                    UserType = registration.UserType,  // 'Member' or 'Worker'
                    RegistrationNo = registration.RegistrationNo,
                    RegistrationNumber = registration.RegistrationNo,
                    PaymentStatus = registration.PaymentStatus,
                    RegisteredAt = registration.RegisteredAt,
                    IsActive = registration.IsActive,
                    Message = "Login successful"
                };
            }

            // ── 3. No match ───────────────────────────────────────────
            throw new Exception("Invalid email or password");
        }

        // ═══════════════════════════════════════════════════════════════
        // OTHER
        // ═══════════════════════════════════════════════════════════════
        public async Task<bool> UserExistsAsync(string email)
            => await _userRepository.EmailExistsAsync(email);

        public async Task<List<Registration>> GetAllRegistrationsAsync()
            => await _registrationRepository.GetAllRegistrationsAsync();

        public Task<LoginResponseDto> RefreshTokenAsync(RefreshTokenDto refreshTokenDto)
            => throw new NotImplementedException();

        public Task<bool> LogoutAsync(string refreshToken)
            => throw new NotImplementedException();

        public Task<bool> ChangePasswordAsync(string email, string currentPassword, string newPassword)
            => throw new NotImplementedException();

        public Task<bool> ForgotPasswordAsync(string emailOrMobile)
            => throw new NotImplementedException();

        public Task<bool> ResetPasswordAsync(string token, string newPassword)
            => throw new NotImplementedException();
        public async Task SendApprovalConfirmationEmailAsync(
            string to,
            string fullName,
            string registrationNo,
            string userType,
            string plainPassword = "")
        {
            var isWorker = userType?.ToLower() == "worker";
            var typeLabel = isWorker ? "Field Worker" : "Member";
            var color = isWorker ? "#e65100" : "#1a3c6e";
            var subject = $"SMS Foundation — Registration Approved | {registrationNo}";

            // Credentials box — Email ID + Password
            var credentialsSection = !string.IsNullOrWhiteSpace(plainPassword)
                ? $@"
          <div style='background:#e8eaf6; border:2px solid #3949ab; border-radius:10px;
                      padding:24px; margin:24px 0;'>
            <p style='margin:0 0 16px; font-size:13px; color:#3949ab; font-weight:700;
                      text-transform:uppercase; letter-spacing:1.5px; text-align:center;'>
              🔐 Your Login Credentials
            </p>

            <!-- Email ID row -->
            <div style='background:#fff; border-radius:8px; padding:14px 18px;
                        margin-bottom:10px; border:1px solid #e0e0e0;'>
              <p style='margin:0 0 4px; font-size:11px; font-weight:700; color:#888;
                        text-transform:uppercase; letter-spacing:1px;'>Login ID (Email)</p>
              <p style='margin:0; font-size:16px; font-weight:700; color:#1a3c6e;'>
                {to}
              </p>
            </div>

            <!-- Password row -->
            <div style='background:#fff; border-radius:8px; padding:14px 18px;
                        border:1px solid #e0e0e0;'>
              <p style='margin:0 0 4px; font-size:11px; font-weight:700; color:#888;
                        text-transform:uppercase; letter-spacing:1px;'>Password</p>
              <p style='margin:0; font-size:28px; font-weight:900; letter-spacing:8px;
                        color:#2e7d32; font-family:Courier New, monospace;'>
                {plainPassword}
              </p>
            </div>

            <p style='margin:14px 0 0; font-size:12px; color:#777; text-align:center;'>
              Use your <strong>email address</strong> and the <strong>password</strong> above to login.
            </p>
          </div>"
                : string.Empty;

            var body = $@"<!DOCTYPE html>
<html lang='en'>
<head>
  <meta charset='UTF-8'/>
  <style>
    body  {{ font-family:Arial,sans-serif; background:#f0f2f5; margin:0; padding:20px; }}
    .wrap {{ max-width:580px; margin:auto; background:#fff; border-radius:10px;
             overflow:hidden; box-shadow:0 4px 20px rgba(0,0,0,.1); }}
    .hdr  {{ background:{color}; padding:28px 24px; text-align:center; }}
    .hdr h1 {{ color:#fff; margin:0; font-size:22px; }}
    .hdr p  {{ color:rgba(255,255,255,.8); margin:6px 0 0; font-size:13px; }}
    .body {{ padding:32px 28px; }}
    .badge {{ text-align:center; background:#e8f5e9; border:2px dashed #4caf50;
              border-radius:8px; padding:18px; margin:20px 0; }}
    .badge .icon  {{ font-size:40px; }}
    .badge .title {{ font-size:20px; font-weight:800; color:#2e7d32; margin:8px 0 4px; }}
    .badge .regNo {{ font-size:20px; font-weight:800; color:{color};
                     letter-spacing:1px; font-family:monospace; margin-top:6px; }}
    table.info {{ width:100%; border-collapse:collapse; margin:16px 0; }}
    table.info td {{ padding:10px 12px; border-bottom:1px solid #eee; font-size:14px; }}
    table.info td:first-child {{ font-weight:600; color:#555; width:45%; background:#f8f9fc; }}
    table.info tr:last-child td {{ border:none; }}
    .warn {{ background:#fff3e0; border-left:4px solid #ff9800; border-radius:5px;
             padding:12px 14px; font-size:13px; color:#e65100; margin:16px 0; }}
    .steps ol {{ padding-left:20px; margin:0; }}
    .steps li {{ margin-bottom:8px; font-size:14px; color:#444; }}
    .footer {{ background:#f4f6fa; padding:16px; text-align:center;
               font-size:12px; color:#999; border-top:1px solid #eee; }}
  </style>
</head>
<body>
  <div class='wrap'>

    <div class='hdr'>
      <h1>SMS Foundation</h1>
      <p>ISO 9001:2015 Certified</p>
    </div>

    <div class='body'>
      <h2 style='margin-top:0; color:{color};'>Congratulations! 🎉</h2>
      <p>Dear <strong>{fullName}</strong>,</p>
      <p>Your payment has been verified and your <strong>{typeLabel}</strong> registration
         with SMS Foundation has been <strong>approved</strong>. Your account is now active.</p>

      <!-- Approved badge -->
      <div class='badge'>
        <div class='icon'>✅</div>
        <div class='title'>Registration Approved</div>
        <div class='regNo'>{registrationNo}</div>
      </div>

      <!-- Login credentials box -->
      {credentialsSection}

      <!-- Details table -->
      <table class='info'>
        <tr><td>Full Name</td>       <td><strong>{fullName}</strong></td></tr>
        <tr><td>User Type</td>       <td>{typeLabel}</td></tr>
        <tr><td>Registration No.</td><td><strong style='font-family:monospace;color:{color};'>{registrationNo}</strong></td></tr>
        <tr><td>Account Status</td>  <td><strong style='color:#2e7d32;'>Active ✓</strong></td></tr>
        <tr><td>Approved On</td>     <td>{DateTime.Now:dd MMM yyyy, hh:mm tt}</td></tr>
      </table>

      <div class='warn'>
        ⚠️ <strong>Important:</strong> Keep your email ID and password safe.
        Do not share them with anyone.
      </div>

      <div class='steps'>
        <h3 style='color:{color};'>How to Login:</h3>
        <ol>
          <li>Visit the SMS Foundation login page.</li>
          <li>Enter your <strong>email address</strong> as the Login ID.</li>
          <li>Enter your <strong>6-digit password</strong> shown above.</li>
          <li>Contact <a href='mailto:support@smsfoundation.in'>support@smsfoundation.in</a> for any help.</li>
        </ol>
      </div>

      <p>Thank you for joining SMS Foundation!</p>
      <p>Best regards,<br/><strong>SMS Foundation Team</strong></p>
    </div>

    <div class='footer'>
      <p>This is an automated email. Please do not reply.</p>
      <p>&copy; {DateTime.Now.Year} SMS Foundation. All rights reserved.</p>
    </div>

  </div>
</body>
</html>";

            await _emailService.SendEmailAsync(to, subject, body, isHtml: true);
        }

    }



    // ═══════════════════════════════════════════════════════════════════
    // Outside AuthService — static helper class
    // ═══════════════════════════════════════════════════════════════════
    public static class RegistrationNumberGenerator
    {
        public static async Task<string> GenerateRegistrationNumber(
            string userType,
            IRegistrationRepository repository)
        {
            var prefix = userType == "Worker" ? "W" : "M";
            var year = DateTime.UtcNow.Year;
            var month = DateTime.UtcNow.Month.ToString("D2");

            var lastNumber = await repository.GetLastRegistrationNumberAsync(prefix, year, month);
            var newNumber = (lastNumber + 1).ToString("D4");

            return $"SMSF/{prefix}/{year}{month}/{newNumber}";
        }
    }
}

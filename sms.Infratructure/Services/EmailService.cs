using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using sms.Application.Interfaces;

namespace sms.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true)
        {
            try
            {
                // Get email settings from configuration
                var smtpServer = _configuration["EmailSettings:SmtpServer"];
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:Username"];
                var smtpPassword = _configuration["EmailSettings:Password"];
                var fromEmail = _configuration["EmailSettings:FromEmail"];
                var fromName = _configuration["EmailSettings:FromName"] ?? "SMS Foundation";

                using var client = new SmtpClient(smtpServer, smtpPort)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(smtpUsername, smtpPassword)
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml
                };
                mailMessage.To.Add(to);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Email sent successfully to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send email to {to}");
                throw;
            }
        }


        // ============================================================
        // FILE: EmailService.cs  — SendPaymentConfirmationAsync (REPLACE)
        //
        // Changes:
        //   1. Fixed hardcoded "Worker" userType — now uses registrationNumber prefix
        //      to detect Member vs Worker, or pass userType as parameter
        //   2. Fixed broken HTML (misplaced closing tags)
        //   3. Fixed {094} placeholder — now shows actual registrationNumber
        //   4. Added Approve button that calls /api/Auth/approve-payment?token=XXX
        //   5. Token is generated per registration so link works only once
        // ============================================================

        public async Task SendPaymentConfirmationAsync(
            string to,
            string fullName,
            string registrationNumber,
            string utrNumber,
            decimal amount,
            string userType = "Member",      // pass from AuthService
            string approvalToken = "")       // generated before calling this
        {
            var isWorker = userType?.ToLower() == "worker";
            var userTypeLabel = isWorker ? "Field Worker" : "Member";
            var userTypeColor = isWorker ? "#e65100" : "#1a3c6e";   // orange for worker, navy for member
            var amountDisplay = amount.ToString("N0");
            var subject = $"SMS Foundation — Payment Received | {registrationNumber}";

            // Base URL of your API — change to your production URL
            var baseUrl = "https://vgfurnitureapi.runasp.net";
            var approveUrl = $"{baseUrl}/api/Auth/approve-payment?token={approvalToken}";

            var body = $@"<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'/>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'/>
    <style>
        body        {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background: #f0f2f5; }}
        .wrapper    {{ max-width: 620px; margin: 30px auto; background: #ffffff; border-radius: 10px; overflow: hidden; box-shadow: 0 4px 20px rgba(0,0,0,0.1); }}
        .header     {{ background-color: {userTypeColor}; padding: 28px 24px; text-align: center; }}
        .header h1  {{ color: #ffffff; margin: 0; font-size: 24px; letter-spacing: 0.5px; }}
        .header p   {{ color: rgba(255,255,255,0.85); margin: 6px 0 0; font-size: 13px; }}
        .content    {{ padding: 32px 28px; }}
        .conf-box   {{ text-align: center; background: #f4f6fa; border: 2px dashed {userTypeColor}; border-radius: 8px; padding: 18px; margin: 20px 0; }}
        .conf-label {{ font-size: 12px; text-transform: uppercase; letter-spacing: 1px; color: #888; }}
        .conf-value {{ font-size: 26px; font-weight: 800; color: {userTypeColor}; letter-spacing: 1.5px; margin-top: 4px; }}
        .info-table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        .info-table td {{ padding: 10px 12px; border-bottom: 1px solid #eee; font-size: 14px; }}
        .info-table td:first-child {{ font-weight: 600; color: #555; width: 45%; }}
        .info-table tr:last-child td {{ border-bottom: none; }}
        .approve-section {{ text-align: center; background: #e8f5e9; border: 1px solid #c8e6c9; border-radius: 8px; padding: 24px; margin: 24px 0; }}
        .approve-section p {{ margin: 0 0 16px; color: #2e7d32; font-size: 14px; font-weight: 600; }}
        .approve-btn {{ display: inline-block; padding: 14px 36px; background-color: #2e7d32; color: #ffffff !important; text-decoration: none; border-radius: 6px; font-size: 16px; font-weight: 700; letter-spacing: 0.5px; }}
        .approve-btn:hover {{ background-color: #1b5e20; }}
        .approve-note {{ font-size: 11px; color: #888; margin-top: 12px; }}
        .steps ol   {{ padding-left: 20px; margin: 0; }}
        .steps li   {{ margin-bottom: 8px; font-size: 14px; }}
        .warning    {{ background: #fff8e1; border-left: 4px solid #f9a825; padding: 12px 16px; border-radius: 4px; font-size: 13px; margin: 16px 0; }}
        .footer     {{ background: #f4f6fa; padding: 16px 24px; text-align: center; font-size: 12px; color: #999; border-top: 1px solid #e0e0e0; }}
    </style>
</head>
<body>
    <div class='wrapper'>

        <!-- Header -->
        <div class='header'>
            <h1>SMS Foundation</h1>
            <p>ISO 9001:2015 Certified</p>
        </div>

        <!-- Content -->
        <div class='content'>

            <h2 style='margin-top:0; color:{userTypeColor};'>Payment Received 💰</h2>

            <p>Dear <strong>{fullName}</strong>,</p>
            <p>
                We have received your payment for SMS Foundation <strong>{userTypeLabel}</strong> registration.
                Your details are listed below. Once the payment is verified and approved, your account will be activated.
            </p>

            <!-- Registration / Confirmation number -->
            <div class='conf-box'>
                <div class='conf-label'>Registration Number</div>
                <div class='conf-value'>{registrationNumber}</div>
            </div>

            <!-- Payment details table -->
            <table class='info-table'>
                <tr>
                    <td>Full Name</td>
                    <td><strong>{fullName}</strong></td>
                </tr>
                <tr>
                    <td>User Type</td>
                    <td>{userTypeLabel}</td>
                </tr>
                <tr>
                    <td>Amount Paid</td>
                    <td><strong style='color:#2e7d32;'>&#8377;{amountDisplay}</strong></td>
                </tr>
                <tr>
                    <td>UTR / Transaction No.</td>
                    <td><strong>{utrNumber}</strong></td>
                </tr>
                <tr>
                    <td>Payment Status</td>
                    <td><span style='color:#f57c00; font-weight:700;'>Pending Approval</span></td>
                </tr>
            </table>

            <!-- Admin Approve Section -->
            <div class='approve-section'>
                <p>&#x1F510; Admin Action Required — Verify and approve this payment</p>
                <a href='{approveUrl}' class='approve-btn'>
                    &#10003;&nbsp; Approve Payment
                </a>
                <p class='approve-note'>
                    This link can only be used once. Clicking it will mark the payment as Approved
                    and activate the member's account in the database.
                </p>
            </div>

            <div class='warning'>
                <strong>Note:</strong> Only click Approve after verifying the UTR number
                <strong>{utrNumber}</strong> in your bank/UPI statement.
                The approval link expires after first use.
            </div>

            <!-- Next steps for registrant -->
            <div class='steps'>
                <h3 style='color:{userTypeColor};'>What happens next?</h3>
                <ol>
                    <li>Admin verifies the UTR number against bank records.</li>
                    <li>Admin clicks the Approve button above.</li>
                    <li>Your account is activated automatically.</li>
                    <li>You will receive a final activation confirmation email.</li>
                </ol>
            </div>

            <p>
                If you have any questions, contact us at
                <a href='mailto:support@smsfoundation.in'>support@smsfoundation.in</a>.
            </p>

            <p>
                Best regards,<br/>
                <strong>SMS Foundation Team</strong>
            </p>

        </div>

        <!-- Footer -->
        <div class='footer'>
            <p>This is an automated email. Please do not reply directly.</p>
            <p>&copy; {DateTime.Now.Year} SMS Foundation. All rights reserved.</p>
        </div>

    </div>
</body>
</html>";

            await SendEmailAsync(to, subject, body);
        }


        // ── Helper — kept from your original ─────────────────────────────────────────
        private string GetUserTypeColor(string userType)
        {
            return userType?.ToLower() == "worker" ? "#e65100" : "#1a3c6e";
        }


        public async Task SendRegistrationConfirmationAsync(
       string to,
       string fullName,
       string registrationNumber,
       string userType,
       string registrationNo)  // Changed parameter name
        {
            // Your email logic here
            var subject = $"Welcome to SMS Foundation - {registrationNumber}";
            var body = $@"
        <h2>Dear {fullName},</h2>
        <p>Thank you for registering as a {userType}.</p>
        <p>Your Registration Number is: <strong>{registrationNumber}</strong></p>
        <p>Your Registration No is: <strong>{registrationNo}</strong></p>
        <p>Please wait for verification.</p>
    ";

            await SendEmailAsync(to, subject, body);
        }

        public async Task SendWelcomeEmailAsync(string to, string fullName, string userType)
        {
            var subject = $"Welcome to SMS Foundation - Registration Approved!";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #28a745; color: white; padding: 20px; text-align: center; }}
                    .content {{ padding: 20px; background-color: #f9f9f9; }}
                    .credentials {{ background-color: #fff; padding: 15px; border-left: 4px solid #28a745; margin: 20px 0; }}
                    .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
                    .button {{ display: inline-block; padding: 10px 20px; background-color: #28a745; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>Registration Approved!</h1>
                    </div>
                    <div class='content'>
                        <h2>Dear {fullName},</h2>
                        
                        <p>Congratulations! Your registration as a <strong>{userType}</strong> with SMS Foundation has been approved.</p>
                        
                        <div class='credentials'>
                            <h3>Your Login Credentials:</h3>
                            <p><strong>Email:</strong> {to}</p>
                            <p><strong>Password:</strong> [Use the password you set during registration]</p>
                        </div>
                        
                        <p style='text-align: center;'>
                            <a href='#' class='button'>Login to Your Account</a>
                        </p>
                        
                        <p>You can now access your dashboard and start using our services.</p>
                        
                        <p>Best regards,<br/>
                        <strong>SMS Foundation Team</strong></p>
                    </div>
                    <div class='footer'>
                        <p>&copy; 2024 SMS Foundation. All rights reserved.</p>
                    </div>
                </div>
            </body>
            </html>";

            await SendEmailAsync(to, subject, body);
        }

    
    }
}
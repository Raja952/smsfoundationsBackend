using System.Threading.Tasks;

namespace sms.Application.Interfaces
{
    public interface IEmailService
    {
        /// <summary>Base method — sends any email.</summary>
        Task SendEmailAsync(string to, string subject, string body, bool isHtml = true);

        /// <summary>
        /// Sent ONLY after UTR is confirmed (Tab 2 → Tab 3).
        /// Includes an Approve button for admin to click.
        /// userType: "Member" or "Worker"
        /// approvalToken: one-time GUID generated per registration
        /// </summary>
        Task SendPaymentConfirmationAsync(
            string to,
            string fullName,
            string registrationNumber,
            string utrNumber,
            decimal amount,
            string userType = "Member",
            string approvalToken = "");

        /// <summary>
        /// Sent after admin approves the payment.
        /// registrationNo: OurCode (SMS-202504-0001) or SelfCode (WRK-001)
        /// </summary>
        Task SendRegistrationConfirmationAsync(
            string to,
            string fullName,
            string registrationNumber,
            string userType,
            string registrationNo);

        /// <summary>Welcome email after full activation.</summary>
        Task SendWelcomeEmailAsync(string to, string fullName, string userType);
    }
}

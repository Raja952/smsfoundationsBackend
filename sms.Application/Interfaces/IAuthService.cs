using sms.Application.DTOs;
using sms.Domain.Entities;

namespace sms.Application.Interfaces
{
    public interface IAuthService
    {
        // Registration & login
        Task<UserResponseDto> RegisterAsync(RegisterUserDto registerDto);
        Task<UserResponseDto> LoginAsync(LoginDto loginDto);
        Task<bool> UserExistsAsync(string email);

        // Token management
        Task<LoginResponseDto> RefreshTokenAsync(RefreshTokenDto refreshTokenDto);
        Task<bool> LogoutAsync(string refreshToken);

        // Password management
        Task<bool> ChangePasswordAsync(string email, string currentPassword, string newPassword);
        Task<bool> ForgotPasswordAsync(string emailOrMobile);
        Task<bool> ResetPasswordAsync(string token, string newPassword);

        // Payment
        Task<UpdateUtrResponseDto> UpdateUtrAsync(UpdateUtrDto updateUtrDto);

        // Email — called by AuthController ONLY after UTR is confirmed, never at registration
        Task SendPaymentConfirmationEmailAsync(string registrationNumber);

        // Admin
        Task<List<Registration>> GetAllRegistrationsAsync();

        Task<(bool Success, string Message, string RegistrationNo, string FullName, string UserType)>ApprovePaymentAsync(string token);

        Task SendApprovalConfirmationEmailAsync(string to,string fullName,string registrationNo,string userType, string plainPassword = "");


    }
}

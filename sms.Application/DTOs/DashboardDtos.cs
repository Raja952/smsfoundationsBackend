using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sms.Application.DTOs
{
    public class ApproveByRegNoDto
    {
        public string RegistrationNo { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = "Admin";
    }

    public class UpdateRegistrationDto
    {
        public string RegistrationNo { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? Designation { get; set; }
        public string? Skill { get; set; }
        public string? WorkArea { get; set; }
        public string? Experience { get; set; }
        public string? Availability { get; set; }
        public string? PaymentStatus { get; set; }
        public string? Remarks { get; set; }
    }

    public class DeleteRegistrationDto
    {
        public string RegistrationNo { get; set; } = string.Empty;
    }

    public class ApproveResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string RegistrationNo { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserType { get; set; } = string.Empty;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sms.Application.DTOs
{
    // ConfirmPaymentDto.cs
    public class ConfirmPaymentDto
    {
        public string RegistrationNumber { get; set; }
        public string UtrNumber { get; set; }
        public decimal? Amount { get; set; }
    }
}

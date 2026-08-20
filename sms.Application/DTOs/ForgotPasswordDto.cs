using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sms.Application.DTOs
{
    public class ForgotPasswordDto
    {
        [Required]
        public string EmailOrMobile { get; set; }
    }
}

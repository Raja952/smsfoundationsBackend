using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sms.Domain.Entities
{

    public class Registration
    {
        public int Id { get; set; }
        public string UserType { get; set; }
        public string RegistrationNo { get; set; }  // Only ONE registration number

        // Title Selection
        public string Title { get; set; }

        // Personal Information
        public string FullName { get; set; }
        public string FatherName { get; set; }
        public string HusbandName { get; set; }

        // Nominee Fields
        public string Relation { get; set; }
        public string Nominee { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string MobileNumber { get; set; }
        public string Email { get; set; }
        public string AadhaarNumber { get; set; }
        public string PanNumber { get; set; }
        public string AccountNumber { get; set; }
        public string Address { get; set; }

        // Worker Fields
        public string Skill { get; set; }
        public string WorkArea { get; set; }
        public string Experience { get; set; }
        public string Availability { get; set; }

        // Member Fields
        public string Designation { get; set; }

        // Reference Fields
        public string ReferenceCode { get; set; }
        public string ReferenceName { get; set; }

        // Payment
        public string UTRNumber { get; set; }
        public decimal Amount { get; set; }
        public string PaymentStatus { get; set; }
        public decimal? PaymentAmount { get; set; }
        public DateTime? PaymentDate { get; set; }

        // Meta
        public bool TermsAccepted { get; set; }
        public DateTime RegisteredAt { get; set; }
        public bool IsActive { get; set; }
        public string Remarks { get; set; }
        public string? VerifiedBy { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public string? PhotoUrl { get; set; }
    }
}

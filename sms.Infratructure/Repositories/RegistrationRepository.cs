// ============================================================
// FILE: RegistrationRepository.cs  (additions / changes only)
// CHANGES:
//   + GenerateSelfCodeAsync()     → calls sp_GenerateSelfCode
//   + MarkEmailSentAsync()        → calls sp_MarkEmailSent
//   (All existing methods are kept intact — only new methods added below)
// ============================================================

using Microsoft.Data.SqlClient;
using sms.Application.DTOs;
using sms.Application.Interfaces;
using sms.Domain.Entities;
using sms.Infrastructure.Data;
using System.Data;

namespace sms.Infrastructure.Repositories
{
    public class RegistrationRepository : IRegistrationRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public RegistrationRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }


        // ============================================================
        // FILE: RegistrationRepository.cs  — ADD THESE TWO METHODS
        // Paste them alongside GenerateOurCodeAsync / GenerateSelfCodeAsync
        // ============================================================
        public async Task<string> GenerateConfirmationNumberAsync()
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_GenerateConfirmationNumber", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            await connection.OpenAsync();
            var result = await command.ExecuteScalarAsync();
            return result?.ToString() ?? throw new Exception("Failed to generate Confirmation Number");
        }

        /// <summary>
        /// Saves the confirmation number back to the Registrations row
        /// so it's stored permanently and shown in admin / email.
        /// </summary>
        public async Task<bool> SetConfirmationNumberAsync(string registrationNo, string confirmationNumber)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_SetConfirmationNumber", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNo", registrationNo);
            command.Parameters.AddWithValue("@ConfirmationNumber", confirmationNumber);

            await connection.OpenAsync();
            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }



        // ── Existing: GenerateOurCode (Member) ───────────────────────────────
        public async Task<string> GenerateOurCodeAsync()
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_GenerateOurCode", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            await connection.OpenAsync();
            var result = await command.ExecuteScalarAsync();
            return result?.ToString() ?? throw new Exception("Failed to generate OurCode");
        }

        // ── NEW: GenerateSelfCode (Worker) ───────────────────────────────────
        public async Task<string> GenerateSelfCodeAsync()
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_GenerateWorkerCode", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            await connection.OpenAsync();
            var result = await command.ExecuteScalarAsync();
            return result?.ToString() ?? throw new Exception("Failed to generate SelfCode");
        }

        // ── NEW: MarkEmailSent ───────────────────────────────────────────────
        public async Task MarkEmailSentAsync(string registrationNumber)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_MarkEmailSent", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNumber", registrationNumber);

            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();
        }

        // ============================================================
        // ALL EXISTING METHODS BELOW — UNCHANGED
        // ============================================================

        public async Task<(bool EmailExists, bool MobileExists, bool AadhaarExists, bool UTRExists)>
            CheckExistenceAsync(string? email = null, string? mobile = null, string? aadhaar = null, string? utr = null)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_CheckExistence", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@Email", (object?)email ?? DBNull.Value);
            command.Parameters.AddWithValue("@MobileNumber", (object?)mobile ?? DBNull.Value);
            command.Parameters.AddWithValue("@AadhaarNumber", (object?)aadhaar ?? DBNull.Value);
            command.Parameters.AddWithValue("@UTRNumber", (object?)utr ?? DBNull.Value);

            var emailExistsParam = new SqlParameter("@EmailExists", SqlDbType.Bit) { Direction = ParameterDirection.Output };
            var mobileExistsParam = new SqlParameter("@MobileExists", SqlDbType.Bit) { Direction = ParameterDirection.Output };
            var aadhaarExistsParam = new SqlParameter("@AadhaarExists", SqlDbType.Bit) { Direction = ParameterDirection.Output };
            var utrExistsParam = new SqlParameter("@UTRExists", SqlDbType.Bit) { Direction = ParameterDirection.Output };

            command.Parameters.Add(emailExistsParam);
            command.Parameters.Add(mobileExistsParam);
            command.Parameters.Add(aadhaarExistsParam);
            command.Parameters.Add(utrExistsParam);

            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();

            return (
                EmailExists: (bool)emailExistsParam.Value,
                MobileExists: (bool)mobileExistsParam.Value,
                AadhaarExists: (bool)aadhaarExistsParam.Value,
                UTRExists: (bool)utrExistsParam.Value
            );
        }

       // public async Task<bool> EmailExistsAsync(string email) => (await CheckExistenceAsync(email: email)).EmailExists;
        public async Task<bool> MobileExistsAsync(string mobile) => (await CheckExistenceAsync(mobile: mobile)).MobileExists;
        public async Task<bool> AadhaarExistsAsync(string aadhaar) => (await CheckExistenceAsync(aadhaar: aadhaar)).AadhaarExists;
        public async Task<bool> UTRExistsAsync(string utr) => (await CheckExistenceAsync(utr: utr)).UTRExists;

        public async Task<int> GetLastRegistrationNumberAsync(string prefix, int year, string month)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_GetLastRegistrationNumber", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@Year", year);
            command.Parameters.AddWithValue("@Month", month);

            var lastNumberParam = new SqlParameter("@LastNumber", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            command.Parameters.Add(lastNumberParam);

            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();
            return (int)lastNumberParam.Value;
        }

        public async Task<Registration> CreateAsync(Registration registration)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_InsertRegistration", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@UserType", registration.UserType);
            command.Parameters.AddWithValue("@RegistrationNo", registration.RegistrationNo);
            command.Parameters.AddWithValue("@Title", registration.Title);
            command.Parameters.AddWithValue("@FullName", registration.FullName);
            command.Parameters.AddWithValue("@FatherName", (object?)registration.FatherName ?? DBNull.Value);
            command.Parameters.AddWithValue("@HusbandName", (object?)registration.HusbandName ?? DBNull.Value);
            command.Parameters.AddWithValue("@Relation", registration.Relation);
            command.Parameters.AddWithValue("@Nominee", registration.Nominee);
            command.Parameters.AddWithValue("@DateOfBirth", registration.DateOfBirth);
            command.Parameters.AddWithValue("@MobileNumber", registration.MobileNumber);
            command.Parameters.AddWithValue("@Email", registration.Email);
            command.Parameters.AddWithValue("@AadhaarNumber", registration.AadhaarNumber);
            command.Parameters.AddWithValue("@PanNumber", (object?)registration.PanNumber ?? DBNull.Value);
            command.Parameters.AddWithValue("@AccountNumber", registration.AccountNumber);
            command.Parameters.AddWithValue("@Address", registration.Address);
            command.Parameters.AddWithValue("@Skill", (object?)registration.Skill ?? DBNull.Value);
            command.Parameters.AddWithValue("@WorkArea", (object?)registration.WorkArea ?? DBNull.Value);
            command.Parameters.AddWithValue("@Experience", (object?)registration.Experience ?? DBNull.Value);
            command.Parameters.AddWithValue("@Availability", (object?)registration.Availability ?? DBNull.Value);
            command.Parameters.AddWithValue("@Designation", (object?)registration.Designation ?? DBNull.Value);
            command.Parameters.AddWithValue("@ReferenceCode", registration.ReferenceCode);
            command.Parameters.AddWithValue("@ReferenceName", registration.ReferenceName);
            command.Parameters.AddWithValue("@UTRNumber", registration.UTRNumber);
            command.Parameters.AddWithValue("@Amount", registration.Amount);
            command.Parameters.AddWithValue("@PaymentStatus", registration.PaymentStatus);
            command.Parameters.AddWithValue("@TermsAccepted", registration.TermsAccepted);
            command.Parameters.AddWithValue("@RegisteredAt", registration.RegisteredAt);
            command.Parameters.AddWithValue("@IsActive", registration.IsActive);
            command.Parameters.AddWithValue("@Remarks", (object?)registration.Remarks ?? DBNull.Value);
            // ADD this line after @Remarks parameter
            command.Parameters.AddWithValue("@PhotoUrl", (object?)registration.PhotoUrl ?? DBNull.Value);

            var newIdParam = new SqlParameter("@NewId", SqlDbType.Int) { Direction = ParameterDirection.Output };

            command.Parameters.Add(newIdParam);

            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();

            registration.Id = (int)newIdParam.Value;
            return registration;
        }

        public async Task<Registration?> GetByIdAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_GetRegistrationById", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync()) return MapRegistration(reader);
            return null;
        }

        public async Task<IEnumerable<Registration>> GetAllAsync(string? userType = null, string? status = null)
        {
            var registrations = new List<Registration>();
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;

            string query = "SELECT * FROM Registrations WHERE 1=1";
            if (!string.IsNullOrEmpty(userType)) query += " AND UserType = @UserType";
            if (!string.IsNullOrEmpty(status)) query += " AND PaymentStatus = @Status";
            query += " ORDER BY Id DESC";

            var command = new SqlCommand(query, connection);
            if (!string.IsNullOrEmpty(userType)) command.Parameters.AddWithValue("@UserType", userType);
            if (!string.IsNullOrEmpty(status)) command.Parameters.AddWithValue("@Status", status);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) registrations.Add(MapRegistration(reader));
            return registrations;
        }

        public async Task<bool> UpdatePaymentStatusAsync(int id, string status, string? verifiedBy = null)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_UpdatePaymentStatus", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@Status", status);
            command.Parameters.AddWithValue("@VerifiedBy", (object?)verifiedBy ?? DBNull.Value);
            command.Parameters.AddWithValue("@VerifiedAt", status == "Verified" ? DateTime.UtcNow : (object)DBNull.Value);

            await connection.OpenAsync();
            int rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }


        // ============================================================
        // FILE: RegistrationRepository.cs  — REPLACE these two methods
        // ============================================================

        // ── GetByRegistrationNumberAsync ─────────────────────────────────────────────
        // Looks up by RegistrationNo column (= OurCode SMS-202504-0001 or WRK-001)
        // This is exactly what the frontend sends as registrationNumber in the UTR payload.
        public async Task<Registration> GetByRegistrationNumberAsync(string registrationNumber)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;

            if (connection == null)
                throw new Exception("Failed to create database connection");

            using var command = new SqlCommand("sp_GetRegistrationByNumber", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            // @RegistrationNumber maps to RegistrationNo column in the SP (see 03_fix_registration_lookup.sql)
            command.Parameters.AddWithValue("@RegistrationNumber", registrationNumber?.Trim() ?? string.Empty);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new Registration
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    UserType = reader["UserType"]?.ToString(),
                    RegistrationNo = reader["RegistrationNo"]?.ToString(),
                    Title = reader["Title"]?.ToString(),
                    FullName = reader["FullName"]?.ToString(),
                    FatherName = reader["FatherName"] == DBNull.Value ? null : reader["FatherName"]?.ToString(),
                    HusbandName = reader["HusbandName"] == DBNull.Value ? null : reader["HusbandName"]?.ToString(),
                    Relation = reader["Relation"]?.ToString(),
                    Nominee = reader["Nominee"]?.ToString(),
                    Email = reader["Email"]?.ToString(),
                    MobileNumber = reader["MobileNumber"]?.ToString(),
                    PaymentStatus = reader["PaymentStatus"]?.ToString(),
                    UTRNumber = reader["UTRNumber"]?.ToString(),
                    Amount = reader["Amount"] != DBNull.Value ? Convert.ToDecimal(reader["Amount"]) : 0,
                    PaymentAmount = reader["PaymentAmount"] != DBNull.Value ? Convert.ToDecimal(reader["PaymentAmount"]) : (decimal?)null,
                    PaymentDate = reader["PaymentDate"] != DBNull.Value ? Convert.ToDateTime(reader["PaymentDate"]) : (DateTime?)null,
                    ReferenceCode = reader["ReferenceCode"]?.ToString(),
                    ReferenceName = reader["ReferenceName"] == DBNull.Value ? null : reader["ReferenceName"]?.ToString(),
                    DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? Convert.ToDateTime(reader["DateOfBirth"]) : DateTime.MinValue,
                    AadhaarNumber = reader["AadhaarNumber"]?.ToString(),
                    PanNumber = reader["PanNumber"] == DBNull.Value ? null : reader["PanNumber"]?.ToString(),
                    AccountNumber = reader["AccountNumber"]?.ToString(),
                    Address = reader["Address"]?.ToString(),
                    Skill = reader["Skill"] == DBNull.Value ? null : reader["Skill"]?.ToString(),
                    WorkArea = reader["WorkArea"] == DBNull.Value ? null : reader["WorkArea"]?.ToString(),
                    Experience = reader["Experience"] == DBNull.Value ? null : reader["Experience"]?.ToString(),
                    Availability = reader["Availability"] == DBNull.Value ? null : reader["Availability"]?.ToString(),
                    Designation = reader["Designation"] == DBNull.Value ? null : reader["Designation"]?.ToString(),
                    TermsAccepted = reader["TermsAccepted"] != DBNull.Value && Convert.ToBoolean(reader["TermsAccepted"]),
                    RegisteredAt = reader["RegisteredAt"] != DBNull.Value ? Convert.ToDateTime(reader["RegisteredAt"]) : DateTime.UtcNow,
                    IsActive = reader["IsActive"] != DBNull.Value && Convert.ToBoolean(reader["IsActive"]),
                    Remarks = reader["Remarks"] == DBNull.Value ? null : reader["Remarks"]?.ToString(),
                    VerifiedBy = reader["VerifiedBy"] == DBNull.Value ? null : reader["VerifiedBy"]?.ToString(),
                    VerifiedAt = reader["VerifiedAt"] != DBNull.Value ? Convert.ToDateTime(reader["VerifiedAt"]) : (DateTime?)null,
                };
            }

            // Return null — caller checks and throws "Registration not found"
            return null;
        }


        // ── UpdatePaymentWithUTRAsync ─────────────────────────────────────────────────
        // Uses sp_UpdatePaymentWithUTR which searches by RegistrationNo column.
        // The SP raises an error if not found, so rowsAffected == 0 means update failed.
        public async Task<bool> UpdatePaymentWithUTRAsync(
            string registrationNumber, string utrNumber, decimal amount)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;

            if (connection == null)
                throw new Exception("Failed to create database connection");

            using var command = new SqlCommand("sp_UpdatePaymentWithUTR", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@RegistrationNumber", registrationNumber?.Trim() ?? string.Empty);
            command.Parameters.AddWithValue("@UtrNumber", utrNumber?.Trim() ?? string.Empty);
            command.Parameters.AddWithValue("@Amount", amount);

            await connection.OpenAsync();

            // ExecuteScalarAsync reads the SELECT @@ROWCOUNT returned by the SP
            var result = await command.ExecuteScalarAsync();
            var rowsAffected = result != null && result != DBNull.Value
                ? Convert.ToInt32(result)
                : 0;

            return rowsAffected > 0;
        }

        public async Task<List<Registration>> GetAllRegistrationsAsync()
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            using var command = new SqlCommand("sp_GetAllRegistrations", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            var registrations = new List<Registration>();
            while (await reader.ReadAsync())
            {
                registrations.Add(new Registration
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    UserType = reader["UserType"]?.ToString(),
                    RegistrationNo = reader["RegistrationNo"]?.ToString(),
                    FullName = reader["FullName"]?.ToString(),
                    FatherName = reader["FatherName"]?.ToString(),
                    DateOfBirth = Convert.ToDateTime(reader["DateOfBirth"]),
                    MobileNumber = reader["MobileNumber"]?.ToString(),
                    Email = reader["Email"]?.ToString(),
                    AadhaarNumber = reader["AadhaarNumber"]?.ToString(),
                    PanNumber = reader["PanNumber"]?.ToString(),
                    AccountNumber = reader["AccountNumber"]?.ToString(),
                    Address = reader["Address"]?.ToString(),
                    Skill = reader["Skill"]?.ToString(),
                    WorkArea = reader["WorkArea"]?.ToString(),
                    Experience = reader["Experience"]?.ToString(),
                    Availability = reader["Availability"]?.ToString(),
                    Designation = reader["Designation"]?.ToString(),
                    Title = reader["Title"]?.ToString(),
                    HusbandName = reader["HusbandName"]?.ToString(),
                    Relation = reader["Relation"]?.ToString(),
                    Nominee = reader["Nominee"]?.ToString(),
                    ReferenceCode = reader["ReferenceCode"]?.ToString(),
                    ReferenceName = reader["ReferenceName"]?.ToString(),
                    UTRNumber = reader["UTRNumber"]?.ToString(),
                    Amount = reader["Amount"] != DBNull.Value ? Convert.ToDecimal(reader["Amount"]) : 0,
                    PaymentStatus = reader["PaymentStatus"]?.ToString(),
                    TermsAccepted = reader["TermsAccepted"] != DBNull.Value && Convert.ToBoolean(reader["TermsAccepted"]),
                    RegisteredAt = reader["RegisteredAt"] != DBNull.Value ? Convert.ToDateTime(reader["RegisteredAt"]) : DateTime.UtcNow,
                    IsActive = reader["IsActive"] != DBNull.Value && Convert.ToBoolean(reader["IsActive"]),
                    Remarks = reader["Remarks"]?.ToString(),
                    VerifiedBy = reader["VerifiedBy"]?.ToString(),
                    VerifiedAt = reader["VerifiedAt"] != DBNull.Value ? Convert.ToDateTime(reader["VerifiedAt"]) : (DateTime?)null,
                    PaymentAmount = reader["PaymentAmount"] != DBNull.Value ? Convert.ToDecimal(reader["PaymentAmount"]) : (decimal?)null,
                    PaymentDate = reader["PaymentDate"] != DBNull.Value ? Convert.ToDateTime(reader["PaymentDate"]) : (DateTime?)null,
                    PhotoUrl = reader["PhotoUrl"]?.ToString(),
                });
            }
            return registrations;
        }

        // ── Private mapper ───────────────────────────────────────────────────
        private Registration MapRegistration(SqlDataReader reader)
        {
            return new Registration
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                UserType = reader.GetString(reader.GetOrdinal("UserType")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                FatherName = reader.IsDBNull(reader.GetOrdinal("FatherName")) ? null : reader.GetString(reader.GetOrdinal("FatherName")),
                HusbandName = reader.IsDBNull(reader.GetOrdinal("HusbandName")) ? null : reader.GetString(reader.GetOrdinal("HusbandName")),
                Relation = reader.GetString(reader.GetOrdinal("Relation")),
                Nominee = reader.GetString(reader.GetOrdinal("Nominee")),
                DateOfBirth = reader.GetDateTime(reader.GetOrdinal("DateOfBirth")),
                MobileNumber = reader.GetString(reader.GetOrdinal("MobileNumber")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                AadhaarNumber = reader.GetString(reader.GetOrdinal("AadhaarNumber")),
                PanNumber = reader.IsDBNull(reader.GetOrdinal("PanNumber")) ? null : reader.GetString(reader.GetOrdinal("PanNumber")),
                AccountNumber = reader.GetString(reader.GetOrdinal("AccountNumber")),
                Address = reader.GetString(reader.GetOrdinal("Address")),
                Skill = reader.IsDBNull(reader.GetOrdinal("Skill")) ? null : reader.GetString(reader.GetOrdinal("Skill")),
                WorkArea = reader.IsDBNull(reader.GetOrdinal("WorkArea")) ? null : reader.GetString(reader.GetOrdinal("WorkArea")),
                Experience = reader.IsDBNull(reader.GetOrdinal("Experience")) ? null : reader.GetString(reader.GetOrdinal("Experience")),
                Availability = reader.IsDBNull(reader.GetOrdinal("Availability")) ? null : reader.GetString(reader.GetOrdinal("Availability")),
                Designation = reader.IsDBNull(reader.GetOrdinal("Designation")) ? null : reader.GetString(reader.GetOrdinal("Designation")),
                RegistrationNo = reader.GetString(reader.GetOrdinal("RegistrationNo")),
                ReferenceCode = reader.GetString(reader.GetOrdinal("ReferenceCode")),
                ReferenceName = reader.IsDBNull(reader.GetOrdinal("ReferenceName")) ? null : reader.GetString(reader.GetOrdinal("ReferenceName")),
                UTRNumber = reader.GetString(reader.GetOrdinal("UTRNumber")),
                Amount = reader.GetDecimal(reader.GetOrdinal("Amount")),
                PaymentStatus = reader.GetString(reader.GetOrdinal("PaymentStatus")),
                TermsAccepted = reader.GetBoolean(reader.GetOrdinal("TermsAccepted")),
                RegisteredAt = reader.GetDateTime(reader.GetOrdinal("RegisteredAt")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                VerifiedBy = reader.IsDBNull(reader.GetOrdinal("VerifiedBy")) ? null : reader.GetString(reader.GetOrdinal("VerifiedBy")),
                VerifiedAt = reader.IsDBNull(reader.GetOrdinal("VerifiedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("VerifiedAt")),
                Remarks = reader.IsDBNull(reader.GetOrdinal("Remarks")) ? null : reader.GetString(reader.GetOrdinal("Remarks")),
                PaymentAmount = reader.IsDBNull(reader.GetOrdinal("PaymentAmount")) ? null : reader.GetDecimal(reader.GetOrdinal("PaymentAmount")),
                PaymentDate = reader.IsDBNull(reader.GetOrdinal("PaymentDate")) ? null : reader.GetDateTime(reader.GetOrdinal("PaymentDate")),
                PhotoUrl = reader["PhotoUrl"]?.ToString()   // ← ADD THIS

            };
        }

        public async Task<string> GenerateApprovalTokenAsync(string registrationNo)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_GenerateApprovalToken", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNo", registrationNo?.Trim() ?? string.Empty);

            await connection.OpenAsync();
            var result = await command.ExecuteScalarAsync();
            return result?.ToString() ?? throw new Exception("Failed to generate approval token");
        }

        public async Task<(bool Success, string Message, string RegistrationNo, string FullName, string UserType)>
            ApprovePaymentByTokenAsync(string token, string approvedBy = "Admin")
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_ApprovePaymentByToken", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@Token", token?.Trim() ?? string.Empty);
            command.Parameters.AddWithValue("@ApprovedBy", approvedBy?.Trim() ?? "Admin");

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return (
                    Success: Convert.ToBoolean(reader["Success"]),
                    Message: reader["Message"]?.ToString() ?? string.Empty,
                    RegistrationNo: reader["RegistrationNo"]?.ToString() ?? string.Empty,
                    FullName: reader["FullName"]?.ToString() ?? string.Empty,
                    UserType: reader["UserType"]?.ToString() ?? string.Empty
                );
            }

            return (false, "No response from database.", string.Empty, string.Empty, string.Empty);
        }


        public async Task<ApproveResultDto> ApproveByRegistrationNoAsync(string registrationNo, string approvedBy = "Admin")
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_ApproveByRegistrationNo", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNo", registrationNo.Trim());
            command.Parameters.AddWithValue("@ApprovedBy", approvedBy);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new ApproveResultDto
                {
                    Success = Convert.ToBoolean(reader["Success"]),
                    Message = reader["Message"]?.ToString() ?? string.Empty,
                    RegistrationNo = reader.FieldCount > 2 ? reader["RegistrationNo"]?.ToString() ?? string.Empty : string.Empty,
                    FullName = reader.FieldCount > 3 ? reader["FullName"]?.ToString() ?? string.Empty : string.Empty,
                    Email = reader.FieldCount > 4 ? reader["Email"]?.ToString() ?? string.Empty : string.Empty,
                    UserType = reader.FieldCount > 5 ? reader["UserType"]?.ToString() ?? string.Empty : string.Empty,
                };
            }

            return new ApproveResultDto { Success = false, Message = "No response from database." };
        }


        public async Task<bool> UpdateRegistrationAsync(UpdateRegistrationDto dto)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_UpdateRegistration", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNo", dto.RegistrationNo.Trim());
            command.Parameters.AddWithValue("@FullName", dto.FullName.Trim());
            command.Parameters.AddWithValue("@MobileNumber", dto.MobileNumber.Trim());
            command.Parameters.AddWithValue("@Email", dto.Email.Trim().ToLower());
            command.Parameters.AddWithValue("@Address", dto.Address.Trim());
            command.Parameters.AddWithValue("@Designation", (object?)dto.Designation ?? DBNull.Value);
            command.Parameters.AddWithValue("@Skill", (object?)dto.Skill ?? DBNull.Value);
            command.Parameters.AddWithValue("@WorkArea", (object?)dto.WorkArea ?? DBNull.Value);
            command.Parameters.AddWithValue("@Experience", (object?)dto.Experience ?? DBNull.Value);
            command.Parameters.AddWithValue("@Availability", (object?)dto.Availability ?? DBNull.Value);
            command.Parameters.AddWithValue("@PaymentStatus", (object?)dto.PaymentStatus ?? DBNull.Value);
            command.Parameters.AddWithValue("@Remarks", (object?)dto.Remarks ?? DBNull.Value);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return Convert.ToBoolean(reader["Success"]);
            return false;
        }

        public async Task<bool> DeleteRegistrationAsync(string registrationNo)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_DeleteRegistration", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNo", registrationNo.Trim());

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return Convert.ToBoolean(reader["Success"]);
            return false;
        }

        public async Task SaveUserPasswordAsync(string registrationNo, string password)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("sp_SaveUserPassword", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@RegistrationNo", registrationNo);
            command.Parameters.AddWithValue("@Password", password);

            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();
        }

        public async Task<Registration?> ValidateRegistrationUserAsync(
    string email, string password)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;

            var command = new SqlCommand("sp_ValidateRegistrationUser", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@Email", email?.Trim().ToLower() ?? string.Empty);
            command.Parameters.AddWithValue("@Password", password?.Trim() ?? string.Empty);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new Registration
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    RegistrationNo = reader["RegistrationNo"]?.ToString(),
                    FullName = reader["FullName"]?.ToString(),
                    Email = reader["Email"]?.ToString(),
                    MobileNumber = reader["MobileNumber"]?.ToString(),
                    UserType = reader["UserType"]?.ToString(),
                    PaymentStatus = reader["PaymentStatus"]?.ToString(),
                    IsActive = reader["IsActive"] != DBNull.Value && Convert.ToBoolean(reader["IsActive"]),
                    RegisteredAt = reader["RegisteredAt"] != DBNull.Value
                                         ? Convert.ToDateTime(reader["RegisteredAt"])
                                         : DateTime.UtcNow,
                };
            }

            return null;
        }



    }
}

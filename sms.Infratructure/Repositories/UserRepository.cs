using System.Data;
using Microsoft.Data.SqlClient;
using sms.Application.Interfaces;
using sms.Domain.Entities;
using sms.Infrastructure.Data;

namespace sms.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public UserRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("SELECT * FROM Users WHERE Id = @Id", connection);
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapUserFromReader(reader);
            }
            return null;
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("SELECT * FROM Users WHERE Email = @Email", connection);
            command.Parameters.AddWithValue("@Email", email);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapUserFromReader(reader);
            }
            return null;
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            var users = new List<User>();

            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("SELECT * FROM Users ORDER BY Id DESC", connection);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                users.Add(MapUserFromReader(reader));
            }

            return users;
        }

        public async Task<int> CreateAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand(@"
                INSERT INTO Users (
                    FirstName, LastName, Email, Password, 
                    PhoneNumber, CreatedAt, IsActive
                ) VALUES (
                    @FirstName, @LastName, @Email, @Password,
                    @PhoneNumber, @CreatedAt, @IsActive
                );
                SELECT SCOPE_IDENTITY();", connection);

            command.Parameters.AddWithValue("@FirstName", user.FirstName);
            command.Parameters.AddWithValue("@LastName", user.LastName);
            command.Parameters.AddWithValue("@Email", user.Email);
            command.Parameters.AddWithValue("@Password", user.Password);
            command.Parameters.AddWithValue("@PhoneNumber", (object?)user.PhoneNumber ?? DBNull.Value);
            command.Parameters.AddWithValue("@CreatedAt", user.CreatedAt);
            command.Parameters.AddWithValue("@IsActive", user.IsActive);

            await connection.OpenAsync();
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> UpdateAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand(@"
                UPDATE Users SET
                    FirstName = @FirstName,
                    LastName = @LastName,
                    Email = @Email,
                    PhoneNumber = @PhoneNumber,
                    IsActive = @IsActive
                WHERE Id = @Id", connection);

            command.Parameters.AddWithValue("@FirstName", user.FirstName);
            command.Parameters.AddWithValue("@LastName", user.LastName);
            command.Parameters.AddWithValue("@Email", user.Email);
            command.Parameters.AddWithValue("@PhoneNumber", (object?)user.PhoneNumber ?? DBNull.Value);
            command.Parameters.AddWithValue("@IsActive", user.IsActive);
            command.Parameters.AddWithValue("@Id", user.Id);

            await connection.OpenAsync();
            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("DELETE FROM Users WHERE Id = @Id", connection);
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync();
            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;
            var command = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Email = @Email", connection);
            command.Parameters.AddWithValue("@Email", email);

            await connection.OpenAsync();
            var count = (int)await command.ExecuteScalarAsync();
            return count > 0;
        }


        public async Task<Registration?> ValidateUserAsync(string email, string password)
        {
            using var connection = _connectionFactory.CreateConnection() as SqlConnection;

            var command = new SqlCommand("sp_ValidateUser", connection)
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
                    FullName = reader["FullName"]?.ToString() ?? string.Empty,
                    Email = reader["Email"]?.ToString() ?? string.Empty,
                    MobileNumber = reader["MobileNumber"]?.ToString() ?? string.Empty,
                    UserType = reader["UserType"]?.ToString() ?? string.Empty,
                    RegistrationNo = reader["RegistrationNo"]?.ToString() ?? string.Empty,
                    PaymentStatus = reader["PaymentStatus"]?.ToString() ?? string.Empty,
                    IsActive = reader["IsActive"] != DBNull.Value &&
                                     Convert.ToBoolean(reader["IsActive"]),
                    RegisteredAt = reader["RegisteredAt"] != DBNull.Value
                                         ? Convert.ToDateTime(reader["RegisteredAt"])
                                         : DateTime.UtcNow,
                };
            }

            return null;
        }

        private User MapUserFromReader(SqlDataReader reader)
        {
            return new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                FirstName = reader.GetString(reader.GetOrdinal("FirstName")),
                LastName = reader.GetString(reader.GetOrdinal("LastName")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                Password = reader.GetString(reader.GetOrdinal("Password")),
                PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("PhoneNumber")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }

        public Task CreateAsync(UserResponseDto user)
        {
            throw new NotImplementedException();
        }
    }
}
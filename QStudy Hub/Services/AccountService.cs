using System.Security.Cryptography;
using System.Text;
using MySqlConnector;
using QStudy_Hub.Models;
using QStudy_Hub.Utilities;

namespace QStudy_Hub.Services;

public sealed class AccountService
{
    public async Task<UserProfile?> GetProfileAsync(int userId, CancellationToken token = default)
    {
        await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = "SELECT user_id,full_name,username,email,profile_picture FROM users WHERE user_id=@user AND status='Active'"; command.Parameters.AddWithValue("@user", userId); await using var reader = await command.ExecuteReaderAsync(token); if (!await reader.ReadAsync(token)) return null; return new UserProfile(reader.GetInt32("user_id"), reader.GetString("full_name"), reader.GetString("username"), reader.GetString("email"), reader.IsDBNull(reader.GetOrdinal("profile_picture")) ? null : reader.GetString("profile_picture"));
    }

    public async Task UpdateProfileAsync(int userId, string fullName, string email, string? profilePicture, CancellationToken token = default)
    {
        await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = "UPDATE users SET full_name=@name,email=@email,profile_picture=COALESCE(@picture,profile_picture) WHERE user_id=@user"; command.Parameters.AddWithValue("@name", InputValidator.Required(fullName, "Full name", 120)); command.Parameters.AddWithValue("@email", InputValidator.Email(email)); command.Parameters.AddWithValue("@picture", profilePicture ?? (object)DBNull.Value); command.Parameters.AddWithValue("@user", userId); await command.ExecuteNonQueryAsync(token);
    }

    public async Task<string> CreateRememberTokenAsync(int userId, CancellationToken token = default)
    {
        var tokenValue = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)); var hash = Hash(tokenValue); await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = "UPDATE users SET remember_token_hash=@hash WHERE user_id=@user"; command.Parameters.AddWithValue("@hash", hash); command.Parameters.AddWithValue("@user", userId); await command.ExecuteNonQueryAsync(token); return tokenValue;
    }

    public async Task<UserProfile?> LoginWithRememberTokenAsync(string tokenValue, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(tokenValue)) return null; await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = "SELECT user_id,full_name,username,email,profile_picture FROM users WHERE remember_token_hash=@hash AND status='Active'"; command.Parameters.AddWithValue("@hash", Hash(tokenValue)); await using var reader = await command.ExecuteReaderAsync(token); if (!await reader.ReadAsync(token)) return null; return new UserProfile(reader.GetInt32("user_id"),reader.GetString("full_name"),reader.GetString("username"),reader.GetString("email"),reader.IsDBNull(reader.GetOrdinal("profile_picture"))?null:reader.GetString("profile_picture"));
    }

    public async Task<bool> RequestPasswordResetAsync(string email, CancellationToken token = default)
    {
        var resetToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)); await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = "UPDATE users SET password_reset_token_hash=@hash,password_reset_expires_at=DATE_ADD(NOW(),INTERVAL 30 MINUTE) WHERE email=@email AND status='Active'"; command.Parameters.AddWithValue("@hash", Hash(resetToken)); command.Parameters.AddWithValue("@email", InputValidator.Email(email)); var changed = await command.ExecuteNonQueryAsync(token); return changed > 0;
    }

    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

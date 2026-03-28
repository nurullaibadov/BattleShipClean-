using System.Security.Cryptography;
using BattleshipGame.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BattleshipGame.Infrastructure.Services;

public class PasswordService : IPasswordService
{
    public string HashPassword(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));

    public bool VerifyPassword(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);

    public string GenerateRandomToken()
    {
        var bytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes)
            .Replace("+", "-").Replace("/", "_").Replace("=", "");
    }
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendEmailVerificationAsync(string email, string username, string token)
    {
        var baseUrl = _config["App:BaseUrl"] ?? "https://localhost:5001";
        var verifyUrl = $"{baseUrl}/api/auth/verify-email?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

        _logger.LogInformation("[EMAIL] Verification to {Email}: {Url}", email, verifyUrl);
        // TODO: Integrate SMTP / SendGrid / Mailkit here
        await Task.CompletedTask;
    }

    public async Task SendPasswordResetAsync(string email, string username, string token)
    {
        var baseUrl = _config["App:FrontendUrl"] ?? "https://localhost:3000";
        var resetUrl = $"{baseUrl}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

        _logger.LogInformation("[EMAIL] Password reset to {Email}: {Url}", email, resetUrl);
        await Task.CompletedTask;
    }

    public async Task SendWelcomeAsync(string email, string username)
    {
        _logger.LogInformation("[EMAIL] Welcome email to {Email} ({Username})", email, username);
        await Task.CompletedTask;
    }

    public async Task SendBanNotificationAsync(string email, string username, string reason, DateTime? bannedUntil)
    {
        var until = bannedUntil.HasValue ? bannedUntil.Value.ToString("yyyy-MM-dd") : "permanently";
        _logger.LogInformation("[EMAIL] Ban notification to {Email}: reason={Reason}, until={Until}", email, reason, until);
        await Task.CompletedTask;
    }
}

public class CacheService : ICacheService
{
    private readonly Microsoft.Extensions.Caching.Memory.IMemoryCache _cache;

    public CacheService(Microsoft.Extensions.Caching.Memory.IMemoryCache cache) => _cache = cache;

    public Task<T?> GetAsync<T>(string key)
    {
        _cache.TryGetValue(key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var opts = new Microsoft.Extensions.Caching.Memory.MemoryCacheEntryOptions();
        if (expiry.HasValue) opts.AbsoluteExpirationRelativeToNow = expiry;
        _cache.Set(key, value, opts);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        _cache.Remove(key);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key) =>
        Task.FromResult(_cache.TryGetValue(key, out _));
}

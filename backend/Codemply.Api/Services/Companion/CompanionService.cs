using System.Security.Cryptography;
using System.Text;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Companion;

public record PairingCode(string Code, DateTimeOffset ExpiresAt);

public record PairedDevice(Guid DeviceId, Guid UserId, string Token, string Name);

public interface ICompanionService
{
    Task<PairingCode> IssueCodeAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<PairedDevice?> RedeemAsync(
        string code, string deviceName, CancellationToken cancellationToken = default);

    Task<CompanionDevice?> AuthenticateAsync(
        string token, CancellationToken cancellationToken = default);
}

public class CompanionService(CodemplyDbContext dbContext) : ICompanionService
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    public async Task<PairingCode> IssueCodeAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        await dbContext.CompanionPairingCodes
            .Where(entry => entry.UserId == userId && entry.RedeemedAt == null)
            .ExecuteDeleteAsync(cancellationToken);

        var code = GenerateCode();
        var expiresAt = DateTimeOffset.UtcNow.Add(CodeLifetime);

        dbContext.CompanionPairingCodes.Add(new CompanionPairingCode
        {
            UserId = userId,
            Code = code,
            ExpiresAt = expiresAt
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new PairingCode(code, expiresAt);
    }

    public async Task<PairedDevice?> RedeemAsync(
        string code, string deviceName, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToUpperInvariant().Replace("-", string.Empty);

        var entry = await dbContext.CompanionPairingCodes
            .FirstOrDefaultAsync(
                candidate => candidate.Code == normalized && candidate.RedeemedAt == null,
                cancellationToken);

        if (entry is null || entry.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return null;
        }

        var token = GenerateToken();

        var device = new CompanionDevice
        {
            UserId = entry.UserId,
            Name = string.IsNullOrWhiteSpace(deviceName) ? "Companion" : deviceName.Trim(),
            TokenHash = Hash(token)
        };

        entry.RedeemedAt = DateTimeOffset.UtcNow;
        dbContext.CompanionDevices.Add(device);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new PairedDevice(device.Id, device.UserId, token, device.Name);
    }

    public async Task<CompanionDevice?> AuthenticateAsync(
        string token, CancellationToken cancellationToken = default)
    {
        var hash = Hash(token);

        var device = await dbContext.CompanionDevices
            .FirstOrDefaultAsync(candidate => candidate.TokenHash == hash, cancellationToken);

        if (device is null)
        {
            return null;
        }

        if (device.LastSeenAt is null ||
            DateTimeOffset.UtcNow - device.LastSeenAt > TimeSpan.FromMinutes(1))
        {
            device.LastSeenAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return device;
    }

    private static string GenerateCode()
    {
        var characters = new char[8];

        for (var index = 0; index < characters.Length; index += 1)
        {
            characters[index] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        }

        return new string(characters);
    }

    private static string GenerateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

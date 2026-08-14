using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Codemply.Api.Services;

public interface IApiKeyProtector
{
    string Protect(string plaintextKey);

    string? Unprotect(string ciphertext);

    string Mask(string plaintextKey);
}

public class ApiKeyProtector : IApiKeyProtector
{
    private const string Purpose = "Codemply.ApiKey.v1";

    private readonly IDataProtector _protector;
    private readonly ILogger<ApiKeyProtector> _logger;

    public ApiKeyProtector(IDataProtectionProvider provider, ILogger<ApiKeyProtector> logger)
    {
        _protector = provider.CreateProtector(Purpose);
        _logger = logger;
    }

    public string Protect(string plaintextKey) => _protector.Protect(plaintextKey);

    public string? Unprotect(string ciphertext)
    {
        try
        {
            return _protector.Unprotect(ciphertext);
        }
        catch (CryptographicException ex)
        {
            _logger.LogWarning(ex, "Stored API key could not be decrypted; the learner must re-enter it");
            return null;
        }
    }

    public string Mask(string plaintextKey)
    {
        if (string.IsNullOrEmpty(plaintextKey))
        {
            return string.Empty;
        }

        if (plaintextKey.Length < 12)
        {
            return "****";
        }

        return $"{plaintextKey[..4]}…{plaintextKey[^4..]}";
    }
}

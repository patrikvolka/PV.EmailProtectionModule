using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using PV.EmailProtectionModule.Models;
using System.Security.Cryptography;

namespace PV.EmailProtectionModule.Services
{
    /// <summary>
    /// Režim "Zobrazit po kliknutí": šifrování adres do tokenů a omezení počtu odhalení na IP adresu.
    /// </summary>
    public interface IEmailRevealService
    {
        /// <summary>Zašifruje adresu (včetně případného ?subject=…) do tokenu pro HTML.</summary>
        string CreateToken(string email);

        /// <summary>Dešifruje token. Vrací null pro neplatný nebo podvržený token.</summary>
        string? ReadToken(string token);

        /// <summary>URL endpointu pro odhalení adresy (včetně PathBase tenanta).</summary>
        string GetRevealUrl();

        /// <summary>Započítá požadavek do limitu. Vrací false, pokud klient limit překročil.</summary>
        bool TryConsumeQuota(HttpContext httpContext, EmailProtectionSettings settings);
    }

    public class EmailRevealService : IEmailRevealService
    {
        public const string RevealPath = "/email-protection/reveal";
        public const int MaxTokenLength = 4096;

        private const string ProtectorPurpose = "PV.EmailProtectionModule.Reveal.v1";

        private readonly IDataProtector _protector;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMemoryCache _memoryCache;
        private readonly ShellSettings _shellSettings;
        private readonly ILogger<EmailRevealService> _logger;

        public EmailRevealService(
            IDataProtectionProvider dataProtectionProvider,
            IHttpContextAccessor httpContextAccessor,
            IMemoryCache memoryCache,
            ShellSettings shellSettings,
            ILogger<EmailRevealService> logger)
        {
            // Data Protection je v Orchard Core oddělená pro každého tenanta; klíče zůstávají na serveru.
            _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
            _httpContextAccessor = httpContextAccessor;
            _memoryCache = memoryCache;
            _shellSettings = shellSettings;
            _logger = logger;
        }

        public string CreateToken(string email) => _protector.Protect(email);

        public string? ReadToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length > MaxTokenLength)
                return null;

            try
            {
                return _protector.Unprotect(token);
            }
            catch (CryptographicException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public string GetRevealUrl()
            => (_httpContextAccessor.HttpContext?.Request.PathBase.Value ?? string.Empty) + RevealPath;

        public bool TryConsumeQuota(HttpContext httpContext, EmailProtectionSettings settings)
        {
            var maxRequests = Math.Clamp(settings.RevealMaxRequests, 1, 1000);
            var window = TimeSpan.FromMinutes(Math.Clamp(settings.RevealWindowMinutes, 1, 1440));

            // Pevné časové okno; IMemoryCache je sdílená všemi tenanty, proto klíč obsahuje název tenanta.
            var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var slot = DateTime.UtcNow.Ticks / window.Ticks;
            var key = $"PV.EmailProtection.Reveal:{_shellSettings.Name}:{ip}:{slot}";

            var counter = _memoryCache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = window;
                entry.Size = 1;
                return new RequestCounter();
            })!;

            var count = Interlocked.Increment(ref counter.Value);
            if (count > maxRequests)
            {
                if (count == maxRequests + 1)
                {
                    _logger.LogWarning("EmailProtection: IP {Ip} překročila limit {Max} odhalení adres za {Minutes} min.", ip, maxRequests, window.TotalMinutes);
                }
                return false;
            }

            return true;
        }

        private sealed class RequestCounter
        {
            public int Value;
        }
    }
}

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace 崴正.Services;

// Local standalone access boundary, intended for encrypted SSH forwarding only.
// Single named operator: not a multi-user RBAC system.
public sealed class StandaloneAccess
{
    private readonly string user;
    private readonly byte[] salt;
    private readonly byte[] hash;
    private readonly string? proxyOrigin;
    public StandaloneAccess(IConfiguration config)
    {
        if (config.GetValue<bool>("Standalone:ApiOnly") &&
            config["Standalone:ProxyOrigin"] is { Length: > 0 } origin)
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 ||
                !string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Standalone proxy origin must be a canonical HTTPS origin.");
            proxyOrigin = origin;
        }

        user = config["Standalone:Operator"] ?? "";
        if (!Regex.IsMatch(user, @"\A[a-zA-Z0-9_.-]{1,48}\z") || user.Equals("System", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Standalone operator name is required.");
        try
        {
            salt = Convert.FromHexString(config["Standalone:PasswordSalt"] ?? "");
            hash = Convert.FromHexString(config["Standalone:PasswordHash"] ?? "");
        }
        catch (FormatException) { throw new InvalidOperationException("Invalid standalone password verifier."); }
        if (salt.Length != 16 || hash.Length != 32)
            throw new InvalidOperationException("Standalone password verifier is required.");
    }
    private bool Authenticate(string value)
    {
        if (!value.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase) || value.Length > 1024) return false;
        try
        {
            var decoded = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(value[6..]));
            var split = decoded.IndexOf(':');
            if (split < 1) return false;
            var password = decoded[(split + 1)..];
            if (password.Length is < 16 or > 256) return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, hash) && decoded[..split] == user;
        }
        catch (Exception ex) when (ex is FormatException or DecoderFallbackException) { return false; }
    }
    public async Task Invoke(HttpContext context, Func<Task> next)
    {
        var request = context.Request;
        // Prevent DNS rebinding and restrict host names to the tunnel's local origin.
        var host = request.Host.Host;
        if (!string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            && host != "127.0.0.1" && host != "[::1]" && host != "::1")
        { context.Response.StatusCode = 403; return; }
        if (request.Path == "/health/live" && HttpMethods.IsGet(request.Method))
        { await next(); return; }
        context.Response.Headers.CacheControl = "no-store";
        if (!Authenticate(request.Headers.Authorization.ToString()))
        {
            context.Response.StatusCode = 401;
            context.Response.Headers.WWWAuthenticate = "Basic realm=\"2A Standalone\", charset=\"UTF-8\"";
            return;
        }
        var origin = request.Headers.Origin.ToString();
        var fetchSite = request.Headers["Sec-Fetch-Site"].ToString();
        var expectedOrigin = proxyOrigin ?? request.Scheme + "://" + request.Host.Value;
        if (fetchSite == "cross-site" || (origin.Length > 0 && !string.Equals(origin, expectedOrigin, StringComparison.OrdinalIgnoreCase)))
        { context.Response.StatusCode = 403; return; }
        // Browser form submissions cannot supply a custom header without CORS.
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method)
            && request.Headers["X-2A-Request"].ToString() != "1")
        { context.Response.StatusCode = 403; return; }
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, user), new Claim(ClaimTypes.Role, "Operator")], "StandaloneBasic"));
        await next();
    }
}

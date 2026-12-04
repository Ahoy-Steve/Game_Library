using System.Security.Cryptography;
using System.Text;
using SharpQuest.Contracts;

namespace Capstone.Api;

public sealed class ApiKeyFilter(IConfiguration configuration) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var configured = configuration[ApiConventions.ApiKeySetting];
        string? presented = context.HttpContext.Request.Headers[ApiConventions.ApiKeyHeader];

        return KeyMatches(configured, presented)
            ? await next(context)
            : TypedResults.Unauthorized();
    }
    
    public static bool KeyMatches(string? configured, string? presented)
    {
        if (string.IsNullOrEmpty(configured) || string.IsNullOrEmpty(presented))
            return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(configured), Encoding.UTF8.GetBytes(presented));
    }
}
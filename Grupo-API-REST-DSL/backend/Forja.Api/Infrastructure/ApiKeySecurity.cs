using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Forja.Api.Infrastructure;

public static class ApiKeySecurity
{
    public static void Register(IServiceCollection services)
    {
        services.AddAuthentication("ApiKey").AddScheme<AuthenticationSchemeOptions,ApiKeyHandler>("ApiKey",_=>{});
        services.AddAuthorization();
    }
}
public class ApiKeyHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IConfiguration configuration)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options,logger,encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? key=configuration["WriteKey"];
        string candidate=Request.Headers["X-Api-Key"].ToString();
        if(string.IsNullOrEmpty(candidate))return Task.FromResult(AuthenticateResult.NoResult());
        if(string.IsNullOrEmpty(key) || !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(candidate)),SHA256.HashData(Encoding.UTF8.GetBytes(key))))
            return Task.FromResult(AuthenticateResult.Fail("Credencial de escritura inválida."));
        var identity=new ClaimsIdentity([new Claim(ClaimTypes.Name,"Operador de Forja")],Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity),Scheme.Name)));
    }
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode=401;
        Response.Headers.WWWAuthenticate="ApiKey";
        await Response.WriteAsJsonAsync(new {title="Escritura protegida",detail="Introduce la credencial de escritura en Configuración o envía X-Api-Key.",status=401});
    }
}

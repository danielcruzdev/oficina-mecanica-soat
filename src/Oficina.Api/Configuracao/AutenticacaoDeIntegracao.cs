using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Oficina.Api.Configuracao;

internal sealed class TokenDeIntegracaoOptions : AuthenticationSchemeOptions
{
    /// <summary>Vem de variável de ambiente, nunca do repositório.</summary>
    public string Token { get; set; } = "";
}

/// <summary>Autentica sistemas externos por um token fixo no cabeçalho X-Integracao-Token.</summary>
internal sealed class AutenticacaoDeIntegracao(IOptionsMonitor<TokenDeIntegracaoOptions> options, ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<TokenDeIntegracaoOptions>(options, logger, encoder)
{
    public const string Esquema = "Integracao";
    public const string Cabecalho = "X-Integracao-Token";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Cabecalho, out var recebido))
            return Task.FromResult(AuthenticateResult.NoResult());

        // Comparação em tempo constante: o tempo de resposta não revela quantos caracteres estão certos.
        if (!CryptographicOperations.FixedTimeEquals(Hash(recebido.ToString()), Hash(Options.Token)))
            return Task.FromResult(AuthenticateResult.Fail("Token de integração inválido."));

        var sistema = new ClaimsPrincipal(new ClaimsIdentity(Esquema));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(sistema, Esquema)));
    }

    private static byte[] Hash(string valor) => SHA256.HashData(Encoding.UTF8.GetBytes(valor));
}

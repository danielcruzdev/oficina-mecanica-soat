using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Identidade;

namespace Oficina.Application.Identidade;

public sealed record LoginRequest(string Login, string Senha);

public sealed class AutenticarFuncionario(VerificacaoDeCredenciais credenciais, ITokenService tokens)
{
    public async Task<TokenGerado> ExecutarAsync(LoginRequest request, CancellationToken ct = default)
    {
        var usuario = await credenciais.VerificarAsync(request.Login, request.Senha, ct);
        return usuario.Papel == Papel.Cliente ? throw new CredenciaisInvalidasException() : tokens.Gerar(usuario);
    }
}

using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Clientes;
using Oficina.Domain.Comum;
using Oficina.Domain.Identidade;

namespace Oficina.Application.Identidade;

public sealed record LoginClienteRequest(string Documento, string Senha);

public sealed class AutenticarCliente(VerificacaoDeCredenciais credenciais, ITokenService tokens)
{
    public async Task<TokenGerado> ExecutarAsync(LoginClienteRequest request, CancellationToken ct = default)
    {
        var usuario = await credenciais.VerificarAsync(NormalizarDocumento(request.Documento), request.Senha, ct);
        return usuario.Papel != Papel.Cliente ? throw new CredenciaisInvalidasException() : tokens.Gerar(usuario);
    }

    /// <summary>Documento inválido responde como credencial inválida, sem explicar o motivo.</summary>
    private static string NormalizarDocumento(string documento)
    {
        try
        {
            return Documento.Criar(documento).Numero;
        }
        catch (DadoInvalidoException)
        {
            throw new CredenciaisInvalidasException();
        }
    }
}

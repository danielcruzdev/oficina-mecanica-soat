using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Identidade;

namespace Oficina.Application.Identidade;

/// <summary>Mesma resposta para usuário inexistente e senha errada (não revela quais logins existem).</summary>
public sealed class VerificacaoDeCredenciais(IUsuarioRepository usuarios, ISenhaHasher hasher)
{
    public async Task<Usuario> VerificarAsync(string? login, string? senha, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(senha))
            throw new CredenciaisInvalidasException();

        var usuario = await usuarios.ObterPorLoginAsync(login, ct);
        if (usuario is null || !usuario.Ativo || !hasher.Verificar(usuario.SenhaHash, senha))
            throw new CredenciaisInvalidasException();

        return usuario;
    }
}

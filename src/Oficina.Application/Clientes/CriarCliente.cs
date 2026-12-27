using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Clientes;
using Oficina.Domain.Comum;
using Oficina.Domain.Identidade;

namespace Oficina.Application.Clientes;

/// <param name="Senha">Opcional. Se informada, cria o acesso do cliente à API (login = CPF/CNPJ).</param>
public sealed record CriarClienteRequest(string Documento, string Nome, string? Email, string? Telefone, string? Senha);

public sealed class CriarCliente(
    IClienteRepository clientes,
    IUsuarioRepository usuarios,
    ISenhaHasher hasher,
    IUnitOfWork unitOfWork)
{
    public const int TamanhoMinimoSenha = 6;

    public async Task<Cliente> ExecutarAsync(CriarClienteRequest request, CancellationToken ct = default)
    {
        var documento = Documento.Criar(request.Documento);
        if (await clientes.ObterPorDocumentoAsync(documento, ct) is not null)
            throw new ConflitoException("Já existe um cliente com este CPF/CNPJ.");

        var cliente = new Cliente(documento, request.Nome, request.Email, request.Telefone);
        clientes.Adicionar(cliente);
        if (!string.IsNullOrEmpty(request.Senha))
            CriarAcesso(cliente, request.Senha);

        await unitOfWork.SalvarAsync(ct);
        return cliente;
    }

    private void CriarAcesso(Cliente cliente, string senha)
    {
        if (senha.Length < TamanhoMinimoSenha)
            throw new DadoInvalidoException($"A senha deve ter pelo menos {TamanhoMinimoSenha} caracteres.");

        usuarios.Adicionar(Usuario.DoCliente(cliente, hasher.Gerar(senha)));
    }
}

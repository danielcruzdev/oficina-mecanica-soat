using Oficina.Application.Abstracoes;
using Oficina.Domain.Clientes;

namespace Oficina.Application.Clientes;

public sealed record AtualizarClienteRequest(string Nome, string? Email, string? Telefone);

public sealed class AtualizarCliente(IClienteRepository clientes, IUnitOfWork unitOfWork)
{
    public async Task<Cliente> ExecutarAsync(Guid id, AtualizarClienteRequest request, CancellationToken ct = default)
    {
        var cliente = await clientes.CarregarAsync(id, ct);
        cliente.Atualizar(request.Nome, request.Email, request.Telefone);
        await unitOfWork.SalvarAsync(ct);
        return cliente;
    }
}

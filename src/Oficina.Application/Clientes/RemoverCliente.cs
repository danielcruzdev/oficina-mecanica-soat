using Oficina.Application.Abstracoes;
using Oficina.Domain.Clientes;

namespace Oficina.Application.Clientes;

/// <summary>Remoção lógica: o histórico de OS do cliente é preservado.</summary>
public sealed class RemoverCliente(IClienteRepository clientes, IUnitOfWork unitOfWork)
{
    public async Task ExecutarAsync(Guid id, CancellationToken ct = default)
    {
        var cliente = await clientes.CarregarAsync(id, ct);
        cliente.Inativar();
        await unitOfWork.SalvarAsync(ct);
    }
}

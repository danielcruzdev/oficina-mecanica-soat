using Oficina.Domain.Clientes;

namespace Oficina.Application.Clientes;

public sealed class ObterCliente(IClienteRepository clientes)
{
    public Task<Cliente> ExecutarAsync(Guid id, CancellationToken ct = default) => clientes.CarregarAsync(id, ct);
}

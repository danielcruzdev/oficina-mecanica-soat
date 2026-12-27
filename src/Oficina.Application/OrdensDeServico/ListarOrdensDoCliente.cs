using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed class ListarOrdensDoCliente(IOrdemDeServicoRepository ordens)
{
    public Task<IReadOnlyList<OrdemDeServico>> ExecutarAsync(Guid clienteId, CancellationToken ct = default) =>
        ordens.ListarPorClienteAsync(clienteId, ct);
}

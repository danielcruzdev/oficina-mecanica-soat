using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed class ObterOrdemDoCliente(IOrdemDeServicoRepository ordens, DetalhamentoDaOrdem detalhamento)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, Guid clienteId, CancellationToken ct = default) =>
        await detalhamento.DetalharAsync(await ordens.CarregarDoClienteAsync(id, clienteId, ct), ct);
}

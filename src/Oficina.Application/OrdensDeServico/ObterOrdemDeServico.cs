using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed class ObterOrdemDeServico(IOrdemDeServicoRepository ordens, DetalhamentoDaOrdem detalhamento)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, CancellationToken ct = default) =>
        await detalhamento.DetalharAsync(await ordens.CarregarAsync(id, ct), ct);
}

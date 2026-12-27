using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed class ConsultarStatusDaOrdem(IOrdemDeServicoRepository ordens)
{
    public Task<OrdemDeServico> ExecutarAsync(Guid id, CancellationToken ct = default) => ordens.CarregarAsync(id, ct);
}

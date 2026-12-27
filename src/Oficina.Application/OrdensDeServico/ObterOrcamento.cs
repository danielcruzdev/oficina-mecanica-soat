using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

/// <summary>Devolve a OS, que contém o orçamento e os itens que o compõem.</summary>
public sealed class ObterOrcamento(IOrdemDeServicoRepository ordens)
{
    public Task<OrdemDeServico> ExecutarAsync(Guid id, CancellationToken ct = default) => ordens.CarregarAsync(id, ct);
}

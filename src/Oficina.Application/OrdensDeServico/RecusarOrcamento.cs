using Oficina.Application.Abstracoes;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed record RecusarOrcamentoRequest(string? Motivo);

public sealed class RecusarOrcamento(
    IOrdemDeServicoRepository ordens,
    DetalhamentoDaOrdem detalhamento,
    IUnitOfWork unitOfWork,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, Guid clienteId, Guid usuarioId,
        RecusarOrcamentoRequest request, CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarDoClienteAsync(id, clienteId, ct);
        ordem.RecusarOrcamento(request.Motivo, usuarioId, relogio.GetUtcNow());
        await unitOfWork.SalvarAsync(ct);
        return await detalhamento.DetalharAsync(ordem, ct);
    }
}

using Oficina.Application.Abstracoes;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed class IniciarDiagnostico(
    IOrdemDeServicoRepository ordens,
    DetalhamentoDaOrdem detalhamento,
    IUnitOfWork unitOfWork,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        ordem.IniciarDiagnostico(usuarioId, relogio.GetUtcNow());
        await unitOfWork.SalvarAsync(ct);
        return await detalhamento.DetalharAsync(ordem, ct);
    }
}

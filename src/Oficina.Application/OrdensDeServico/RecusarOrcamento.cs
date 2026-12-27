using Oficina.Application.Abstracoes;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed record RecusarOrcamentoRequest(string? Motivo);

public sealed class RecusarOrcamento(
    IOrdemDeServicoRepository ordens,
    DetalhamentoDaOrdem detalhamento,
    IUnitOfWork unitOfWork,
    INotificadorDeCliente notificador,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, Guid clienteId, Guid usuarioId,
        RecusarOrcamentoRequest request, CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarDoClienteAsync(id, clienteId, ct);
        ordem.RecusarOrcamento(request.Motivo, usuarioId, relogio.GetUtcNow());
        await unitOfWork.SalvarAsync(ct);

        var detalhada = await detalhamento.DetalharAsync(ordem, ct);
        await notificador.NotificarStatusAsync(ordem, detalhada.Cliente);
        return detalhada;
    }
}

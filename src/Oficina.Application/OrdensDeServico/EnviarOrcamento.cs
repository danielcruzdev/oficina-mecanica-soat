using Oficina.Application.Abstracoes;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

/// <summary>O "envio" disponibiliza o orçamento na API do cliente e leva a OS para AguardandoAprovacao.</summary>
public sealed class EnviarOrcamento(
    IOrdemDeServicoRepository ordens,
    DetalhamentoDaOrdem detalhamento,
    IUnitOfWork unitOfWork,
    INotificadorDeCliente notificador,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        ordem.EnviarOrcamento(usuarioId, relogio.GetUtcNow());
        await unitOfWork.SalvarAsync(ct);

        var detalhada = await detalhamento.DetalharAsync(ordem, ct);
        await notificador.NotificarStatusAsync(ordem, detalhada.Cliente);
        return detalhada;
    }
}

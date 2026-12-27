using Oficina.Application.Abstracoes;
using Oficina.Domain.Estoque;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

/// <summary>
/// Aprovação + baixa de estoque na mesma transação: se faltar saldo de qualquer peça,
/// a exceção acontece antes do SalvarAsync e nada é gravado.
/// </summary>
public sealed class AprovarOrcamento(
    IOrdemDeServicoRepository ordens,
    IPecaRepository pecas,
    DetalhamentoDaOrdem detalhamento,
    IUnitOfWork unitOfWork,
    INotificadorDeCliente notificador,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(Guid id, Guid clienteId, Guid usuarioId,
        CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarDoClienteAsync(id, clienteId, ct);
        var agora = relogio.GetUtcNow();
        ordem.AprovarOrcamento(usuarioId, agora);
        await BaixarEstoque(ordem, agora, ct);

        await unitOfWork.SalvarAsync(ct);

        var detalhada = await detalhamento.DetalharAsync(ordem, ct);
        await notificador.NotificarStatusAsync(ordem, detalhada.Cliente);
        return detalhada;
    }

    private async Task BaixarEstoque(OrdemDeServico ordem, DateTimeOffset agora, CancellationToken ct)
    {
        var quantidades = ordem.QuantidadePorPeca();
        foreach (var peca in await pecas.ObterPorIdsAsync(quantidades.Keys, ct))
            peca.BaixarPorOS(quantidades[peca.Id], ordem.Id, agora);
    }
}

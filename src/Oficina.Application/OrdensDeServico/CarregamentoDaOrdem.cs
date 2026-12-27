using Oficina.Application.Comum;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

internal static class CarregamentoDaOrdem
{
    public static async Task<OrdemDeServico> CarregarAsync(this IOrdemDeServicoRepository ordens, Guid id,
        CancellationToken ct) =>
        await ordens.ObterPorIdAsync(id, ct) ?? throw new NaoEncontradoException("Ordem de serviço não encontrada.");

    /// <summary>OS de outro cliente responde como inexistente (evita BOLA/IDOR).</summary>
    public static async Task<OrdemDeServico> CarregarDoClienteAsync(this IOrdemDeServicoRepository ordens, Guid id,
        Guid clienteId, CancellationToken ct)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        return ordem.ClienteId == clienteId
            ? ordem
            : throw new NaoEncontradoException("Ordem de serviço não encontrada.");
    }
}

using Oficina.Application.Comum;
using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

internal static class CarregamentoDePeca
{
    public static async Task<Peca> CarregarAsync(this IPecaRepository pecas, Guid id, CancellationToken ct) =>
        await pecas.ObterPorIdAsync(id, ct) ?? throw new NaoEncontradoException("Peça não encontrada.");
}

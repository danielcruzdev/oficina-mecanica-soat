using Oficina.Application.Comum;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

internal static class CarregamentoDeVeiculo
{
    public static async Task<Veiculo> CarregarAsync(this IVeiculoRepository veiculos, Guid id, CancellationToken ct) =>
        await veiculos.ObterPorIdAsync(id, ct) ?? throw new NaoEncontradoException("Veículo não encontrado.");
}

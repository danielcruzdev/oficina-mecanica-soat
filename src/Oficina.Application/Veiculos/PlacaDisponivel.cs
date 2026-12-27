using Oficina.Application.Comum;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

internal static class PlacaDisponivel
{
    /// <param name="veiculoId">Veículo em edição, que pode manter a própria placa.</param>
    public static async Task GarantirPlacaDisponivelAsync(this IVeiculoRepository veiculos, Placa placa,
        Guid? veiculoId, CancellationToken ct)
    {
        var existente = await veiculos.ObterPorPlacaAsync(placa, ct);
        if (existente is not null && existente.Id != veiculoId)
            throw new ConflitoException("Já existe um veículo com esta placa.");
    }
}

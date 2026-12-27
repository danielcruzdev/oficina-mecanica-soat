using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

public sealed class ObterVeiculo(IVeiculoRepository veiculos)
{
    public Task<Veiculo> ExecutarAsync(Guid id, CancellationToken ct = default) => veiculos.CarregarAsync(id, ct);
}

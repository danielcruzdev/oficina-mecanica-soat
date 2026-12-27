using Oficina.Domain.Veiculos;

namespace Oficina.Api.Presenters;

public sealed record VeiculoResponse(Guid Id, Guid ClienteId, string Placa, string Marca, string Modelo, int Ano);

public static class VeiculoPresenter
{
    public static VeiculoResponse Apresentar(Veiculo v) =>
        new(v.Id, v.ClienteId, v.Placa.Valor, v.Marca, v.Modelo, v.Ano);

    public static IReadOnlyList<VeiculoResponse> Apresentar(IEnumerable<Veiculo> veiculos) =>
        veiculos.Select(Apresentar).ToList();
}

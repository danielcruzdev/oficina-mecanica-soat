using Oficina.Application.Abstracoes;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

public sealed record AtualizarVeiculoRequest(string Placa, string Marca, string Modelo, int Ano);

public sealed class AtualizarVeiculo(IVeiculoRepository veiculos, IUnitOfWork unitOfWork)
{
    public async Task<Veiculo> ExecutarAsync(Guid id, AtualizarVeiculoRequest request, CancellationToken ct = default)
    {
        var veiculo = await veiculos.CarregarAsync(id, ct);
        var placa = Placa.Criar(request.Placa);
        await veiculos.GarantirPlacaDisponivelAsync(placa, id, ct);

        veiculo.Atualizar(placa, request.Marca, request.Modelo, request.Ano);
        await unitOfWork.SalvarAsync(ct);
        return veiculo;
    }
}

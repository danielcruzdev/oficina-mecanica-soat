using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Clientes;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

public sealed record CriarVeiculoRequest(Guid ClienteId, string Placa, string Marca, string Modelo, int Ano);

public sealed class CriarVeiculo(IVeiculoRepository veiculos, IClienteRepository clientes, IUnitOfWork unitOfWork)
{
    public async Task<Veiculo> ExecutarAsync(CriarVeiculoRequest request, CancellationToken ct = default)
    {
        var placa = Placa.Criar(request.Placa);
        if (await clientes.ObterPorIdAsync(request.ClienteId, ct) is null)
            throw new NaoEncontradoException("Cliente não encontrado.");
        await veiculos.GarantirPlacaDisponivelAsync(placa, null, ct);

        var veiculo = new Veiculo(request.ClienteId, placa, request.Marca, request.Modelo, request.Ano);
        veiculos.Adicionar(veiculo);
        await unitOfWork.SalvarAsync(ct);
        return veiculo;
    }
}

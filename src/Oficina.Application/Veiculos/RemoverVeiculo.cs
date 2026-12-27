using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.OrdensDeServico;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

public sealed class RemoverVeiculo(
    IVeiculoRepository veiculos,
    IOrdemDeServicoRepository ordens,
    IUnitOfWork unitOfWork)
{
    public async Task ExecutarAsync(Guid id, CancellationToken ct = default)
    {
        var veiculo = await veiculos.CarregarAsync(id, ct);
        if (await ordens.ExisteParaVeiculoAsync(id, ct))
            throw new ConflitoException("Veículo possui ordens de serviço e não pode ser removido.");

        veiculos.Remover(veiculo);
        await unitOfWork.SalvarAsync(ct);
    }
}

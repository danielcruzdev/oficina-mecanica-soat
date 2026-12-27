using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed class RemoverPecaDaOrdem(IOrdemDeServicoRepository ordens, IUnitOfWork unitOfWork)
{
    public async Task<OrdemDeServico> ExecutarAsync(Guid id, Guid itemId, CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        if (!ordem.RemoverPeca(itemId))
            throw new NaoEncontradoException("Item de peça não encontrado na OS.");

        await unitOfWork.SalvarAsync(ct);
        return ordem;
    }
}

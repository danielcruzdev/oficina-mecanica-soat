using Oficina.Application.Abstracoes;
using Oficina.Domain.Estoque;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed record AdicionarPecaRequest(Guid PecaId, int Quantidade);

public sealed class AdicionarPecaNaOrdem(
    IOrdemDeServicoRepository ordens,
    IPecaRepository pecas,
    IUnitOfWork unitOfWork)
{
    public async Task<OrdemDeServico> ExecutarAsync(Guid id, AdicionarPecaRequest request,
        CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        await ordem.IncluirPecaAsync(pecas, request, ct);
        await unitOfWork.SalvarAsync(ct);
        return ordem;
    }
}

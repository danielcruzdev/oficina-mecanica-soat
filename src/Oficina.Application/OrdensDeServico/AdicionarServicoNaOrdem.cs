using Oficina.Application.Abstracoes;
using Oficina.Domain.Catalogo;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed record AdicionarServicoRequest(Guid ServicoId);

public sealed class AdicionarServicoNaOrdem(
    IOrdemDeServicoRepository ordens,
    IServicoRepository servicos,
    IUnitOfWork unitOfWork)
{
    public async Task<OrdemDeServico> ExecutarAsync(Guid id, AdicionarServicoRequest request,
        CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        await ordem.IncluirServicoAsync(servicos, request, ct);
        await unitOfWork.SalvarAsync(ct);
        return ordem;
    }
}

using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Comum;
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
        var servico = await servicos.ObterPorIdAsync(request.ServicoId, ct)
            ?? throw new NaoEncontradoException("Serviço não encontrado.");
        if (!servico.Ativo)
            throw new DomainException("Serviço inativo não pode ser incluído na OS.");

        ordem.AdicionarServico(servico.Id, servico.Nome, servico.PrecoMaoDeObra);
        await unitOfWork.SalvarAsync(ct);
        return ordem;
    }
}

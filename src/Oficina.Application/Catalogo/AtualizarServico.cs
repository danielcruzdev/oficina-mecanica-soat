using Oficina.Application.Abstracoes;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Comum;

namespace Oficina.Application.Catalogo;

public sealed class AtualizarServico(IServicoRepository servicos, IUnitOfWork unitOfWork)
{
    public async Task<Servico> ExecutarAsync(Guid id, ServicoRequest request, CancellationToken ct = default)
    {
        var servico = await servicos.CarregarAsync(id, ct);
        servico.Atualizar(request.Nome, request.Descricao, Dinheiro.Criar(request.PrecoMaoDeObra),
            request.TempoEstimadoMinutos);
        await unitOfWork.SalvarAsync(ct);
        return servico;
    }
}

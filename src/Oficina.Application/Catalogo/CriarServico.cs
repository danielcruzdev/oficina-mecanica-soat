using Oficina.Application.Abstracoes;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Comum;

namespace Oficina.Application.Catalogo;

/// <summary>Dados do serviço, usados no cadastro e na atualização.</summary>
public sealed record ServicoRequest(string Nome, string? Descricao, decimal PrecoMaoDeObra, int TempoEstimadoMinutos);

public sealed class CriarServico(IServicoRepository servicos, IUnitOfWork unitOfWork)
{
    public async Task<Servico> ExecutarAsync(ServicoRequest request, CancellationToken ct = default)
    {
        var servico = new Servico(request.Nome, request.Descricao, Dinheiro.Criar(request.PrecoMaoDeObra),
            request.TempoEstimadoMinutos);
        servicos.Adicionar(servico);
        await unitOfWork.SalvarAsync(ct);
        return servico;
    }
}

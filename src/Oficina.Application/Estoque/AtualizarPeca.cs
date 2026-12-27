using Oficina.Application.Abstracoes;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

public sealed record AtualizarPecaRequest(string Nome, TipoItem Tipo, string Unidade, decimal Preco, int EstoqueMinimo);

public sealed class AtualizarPeca(IPecaRepository pecas, IUnitOfWork unitOfWork)
{
    public async Task<Peca> ExecutarAsync(Guid id, AtualizarPecaRequest request, CancellationToken ct = default)
    {
        var peca = await pecas.CarregarAsync(id, ct);
        peca.Atualizar(request.Nome, request.Tipo, request.Unidade, Dinheiro.Criar(request.Preco), request.EstoqueMinimo);
        await unitOfWork.SalvarAsync(ct);
        return peca;
    }
}

using Oficina.Application.Abstracoes;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

public sealed record CriarPecaRequest(string Sku, string Nome, TipoItem Tipo, string Unidade, decimal Preco,
    int EstoqueMinimo, int SaldoInicial);

public sealed class CriarPeca(IPecaRepository pecas, IUnitOfWork unitOfWork, TimeProvider relogio)
{
    public async Task<Peca> ExecutarAsync(CriarPecaRequest request, CancellationToken ct = default)
    {
        var peca = new Peca(request.Sku, request.Nome, request.Tipo, request.Unidade, Dinheiro.Criar(request.Preco),
            request.EstoqueMinimo, request.SaldoInicial, relogio.GetUtcNow());
        pecas.Adicionar(peca);
        await unitOfWork.SalvarAsync(ct);
        return peca;
    }
}

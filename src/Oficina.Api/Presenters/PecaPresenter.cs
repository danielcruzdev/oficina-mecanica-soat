using Oficina.Domain.Estoque;

namespace Oficina.Api.Presenters;

public sealed record PecaResponse(Guid Id, string Sku, string Nome, TipoItem Tipo, string Unidade, decimal Preco,
    int Saldo, int EstoqueMinimo, bool Ativo);

public static class PecaPresenter
{
    public static PecaResponse Apresentar(Peca p) =>
        new(p.Id, p.Sku, p.Nome, p.Tipo, p.Unidade, p.Preco.Valor, p.Saldo, p.EstoqueMinimo, p.Ativo);

    public static IReadOnlyList<PecaResponse> Apresentar(IEnumerable<Peca> pecas) =>
        pecas.Select(Apresentar).ToList();
}

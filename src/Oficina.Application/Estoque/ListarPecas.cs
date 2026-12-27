using Oficina.Application.Comum;
using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

public sealed class ListarPecas(IPecaRepository pecas)
{
    public Task<IReadOnlyList<Peca>> ExecutarAsync(int? pagina, int? tamanhoPagina,
        CancellationToken ct = default)
    {
        var (numero, tamanho) = Paginacao.Normalizar(pagina, tamanhoPagina);
        return pecas.ListarAsync(numero, tamanho, ct);
    }
}

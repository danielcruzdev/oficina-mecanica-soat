using Oficina.Application.Comum;
using Oficina.Domain.Catalogo;

namespace Oficina.Application.Catalogo;

public sealed class ListarServicos(IServicoRepository servicos)
{
    public Task<IReadOnlyList<Servico>> ExecutarAsync(int? pagina, int? tamanhoPagina,
        CancellationToken ct = default)
    {
        var (numero, tamanho) = Paginacao.Normalizar(pagina, tamanhoPagina);
        return servicos.ListarAsync(numero, tamanho, ct);
    }
}

using Oficina.Application.Comum;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.Veiculos;

public sealed class ListarVeiculos(IVeiculoRepository veiculos)
{
    public Task<IReadOnlyList<Veiculo>> ExecutarAsync(Guid? clienteId, int? pagina, int? tamanhoPagina,
        CancellationToken ct = default)
    {
        var (numero, tamanho) = Paginacao.Normalizar(pagina, tamanhoPagina);
        return veiculos.ListarAsync(clienteId, numero, tamanho, ct);
    }
}

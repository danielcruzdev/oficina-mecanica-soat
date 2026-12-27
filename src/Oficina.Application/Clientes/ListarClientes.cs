using Oficina.Application.Comum;
using Oficina.Domain.Clientes;

namespace Oficina.Application.Clientes;

public sealed class ListarClientes(IClienteRepository clientes)
{
    public Task<IReadOnlyList<Cliente>> ExecutarAsync(int? pagina, int? tamanhoPagina,
        CancellationToken ct = default)
    {
        var (numero, tamanho) = Paginacao.Normalizar(pagina, tamanhoPagina);
        return clientes.ListarAsync(numero, tamanho, ct);
    }
}

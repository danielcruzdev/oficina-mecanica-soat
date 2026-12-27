using Oficina.Application.Comum;
using Oficina.Domain.Clientes;

namespace Oficina.Application.Clientes;

internal static class CarregamentoDeCliente
{
    public static async Task<Cliente> CarregarAsync(this IClienteRepository clientes, Guid id, CancellationToken ct) =>
        await clientes.ObterPorIdAsync(id, ct) ?? throw new NaoEncontradoException("Cliente não encontrado.");
}

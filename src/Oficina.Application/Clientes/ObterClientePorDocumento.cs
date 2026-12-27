using Oficina.Application.Comum;
using Oficina.Domain.Clientes;

namespace Oficina.Application.Clientes;

public sealed class ObterClientePorDocumento(IClienteRepository clientes)
{
    public async Task<Cliente> ExecutarAsync(string documento, CancellationToken ct = default) =>
        await clientes.ObterPorDocumentoAsync(Documento.Criar(documento), ct)
            ?? throw new NaoEncontradoException("Cliente não encontrado.");
}

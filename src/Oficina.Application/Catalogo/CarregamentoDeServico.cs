using Oficina.Application.Comum;
using Oficina.Domain.Catalogo;

namespace Oficina.Application.Catalogo;

internal static class CarregamentoDeServico
{
    public static async Task<Servico> CarregarAsync(this IServicoRepository servicos, Guid id, CancellationToken ct) =>
        await servicos.ObterPorIdAsync(id, ct) ?? throw new NaoEncontradoException("Serviço não encontrado.");
}

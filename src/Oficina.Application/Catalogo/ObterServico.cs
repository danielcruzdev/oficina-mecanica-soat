using Oficina.Domain.Catalogo;

namespace Oficina.Application.Catalogo;

public sealed class ObterServico(IServicoRepository servicos)
{
    public Task<Servico> ExecutarAsync(Guid id, CancellationToken ct = default) => servicos.CarregarAsync(id, ct);
}

using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

public sealed class ObterPeca(IPecaRepository pecas)
{
    public Task<Peca> ExecutarAsync(Guid id, CancellationToken ct = default) => pecas.CarregarAsync(id, ct);
}

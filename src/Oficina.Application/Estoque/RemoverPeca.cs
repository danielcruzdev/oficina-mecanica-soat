using Oficina.Application.Abstracoes;
using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

/// <summary>Remoção lógica: o histórico de movimentações e as OS antigas são preservados.</summary>
public sealed class RemoverPeca(IPecaRepository pecas, IUnitOfWork unitOfWork)
{
    public async Task ExecutarAsync(Guid id, CancellationToken ct = default)
    {
        var peca = await pecas.CarregarAsync(id, ct);
        peca.Inativar();
        await unitOfWork.SalvarAsync(ct);
    }
}

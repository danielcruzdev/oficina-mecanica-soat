using Oficina.Application.Abstracoes;
using Oficina.Domain.Estoque;

namespace Oficina.Application.Estoque;

public sealed record EntradaEstoqueRequest(int Quantidade);

public sealed class RegistrarEntradaDeEstoque(IPecaRepository pecas, IUnitOfWork unitOfWork, TimeProvider relogio)
{
    public async Task<Peca> ExecutarAsync(Guid id, EntradaEstoqueRequest request, CancellationToken ct = default)
    {
        var peca = await pecas.CarregarAsync(id, ct);
        peca.RegistrarEntrada(request.Quantidade, relogio.GetUtcNow());
        await unitOfWork.SalvarAsync(ct);
        return peca;
    }
}

using Oficina.Application.Abstracoes;
using Oficina.Domain.Catalogo;

namespace Oficina.Application.Catalogo;

/// <summary>Remoção lógica: OS antigas continuam referenciando o serviço.</summary>
public sealed class RemoverServico(IServicoRepository servicos, IUnitOfWork unitOfWork)
{
    public async Task ExecutarAsync(Guid id, CancellationToken ct = default)
    {
        var servico = await servicos.CarregarAsync(id, ct);
        servico.Inativar();
        await unitOfWork.SalvarAsync(ct);
    }
}

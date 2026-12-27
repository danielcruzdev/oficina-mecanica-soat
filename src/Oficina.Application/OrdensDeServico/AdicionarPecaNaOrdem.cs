using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public sealed record AdicionarPecaRequest(Guid PecaId, int Quantidade);

/// <summary>Valida a disponibilidade no momento da inclusão, sem reservar. A baixa acontece na aprovação.</summary>
public sealed class AdicionarPecaNaOrdem(
    IOrdemDeServicoRepository ordens,
    IPecaRepository pecas,
    IUnitOfWork unitOfWork)
{
    public async Task<OrdemDeServico> ExecutarAsync(Guid id, AdicionarPecaRequest request,
        CancellationToken ct = default)
    {
        var ordem = await ordens.CarregarAsync(id, ct);
        var peca = await pecas.ObterPorIdAsync(request.PecaId, ct)
            ?? throw new NaoEncontradoException("Peça não encontrada.");
        if (!peca.Ativo)
            throw new DomainException("Peça inativa não pode ser incluída na OS.");

        var jaIncluida = ordem.QuantidadePorPeca().GetValueOrDefault(peca.Id);
        if (!peca.TemDisponivel(jaIncluida + request.Quantidade))
            throw new DomainException($"Estoque insuficiente para \"{peca.Nome}\": saldo {peca.Saldo}.");

        ordem.AdicionarPeca(peca.Id, peca.Nome, request.Quantidade, peca.Preco);
        await unitOfWork.SalvarAsync(ct);
        return ordem;
    }
}

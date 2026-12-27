using Oficina.Application.Comum;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

/// <summary>Regras de inclusão usadas na abertura da OS e na inclusão de itens depois dela.</summary>
internal static class InclusaoDeItens
{
    public static async Task IncluirServicoAsync(this OrdemDeServico ordem, IServicoRepository servicos,
        AdicionarServicoRequest request, CancellationToken ct)
    {
        var servico = await servicos.ObterPorIdAsync(request.ServicoId, ct)
            ?? throw new NaoEncontradoException("Serviço não encontrado.");
        if (!servico.Ativo)
            throw new DomainException("Serviço inativo não pode ser incluído na OS.");

        ordem.AdicionarServico(servico.Id, servico.Nome, servico.PrecoMaoDeObra);
    }

    /// <summary>Valida a disponibilidade no momento da inclusão, sem reservar. A baixa acontece na aprovação.</summary>
    public static async Task IncluirPecaAsync(this OrdemDeServico ordem, IPecaRepository pecas,
        AdicionarPecaRequest request, CancellationToken ct)
    {
        var peca = await pecas.ObterPorIdAsync(request.PecaId, ct)
            ?? throw new NaoEncontradoException("Peça não encontrada.");
        if (!peca.Ativo)
            throw new DomainException("Peça inativa não pode ser incluída na OS.");

        var jaIncluida = ordem.QuantidadePorPeca().GetValueOrDefault(peca.Id);
        if (!peca.TemDisponivel(jaIncluida + request.Quantidade))
            throw new DomainException($"Estoque insuficiente para \"{peca.Nome}\": saldo {peca.Saldo}.");

        ordem.AdicionarPeca(peca.Id, peca.Nome, request.Quantidade, peca.Preco);
    }
}

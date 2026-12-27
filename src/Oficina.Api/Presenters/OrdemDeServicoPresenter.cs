using Oficina.Application.OrdensDeServico;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Api.Presenters;

public sealed record ItemServicoResponse(Guid Id, Guid ServicoId, string Nome, decimal Preco);

public sealed record ItemPecaResponse(Guid Id, Guid PecaId, string Nome, int Quantidade, decimal PrecoUnitario,
    decimal Subtotal);

public sealed record OrcamentoResponse(
    int Versao,
    decimal TotalServicos,
    decimal TotalPecas,
    decimal Total,
    SituacaoOrcamento Situacao,
    DateTimeOffset? EnviadoEm,
    DateTimeOffset? DecididoEm,
    string? MotivoRecusa,
    IReadOnlyList<ItemServicoResponse> Servicos,
    IReadOnlyList<ItemPecaResponse> Pecas);

public sealed record HistoricoStatusResponse(StatusOS? De, StatusOS Para, DateTimeOffset OcorridoEm);

public sealed record StatusDaOrdemResponse(string Numero, StatusOS Status);

public sealed record OrdemDeServicoResumoResponse(Guid Id, string Numero, StatusOS Status, Guid ClienteId,
    Guid VeiculoId, DateTimeOffset AbertaEm, decimal Total);

public sealed record OrdemDeServicoResponse(
    Guid Id,
    string Numero,
    StatusOS Status,
    ResultadoOS? Resultado,
    string DescricaoProblema,
    ClienteResponse Cliente,
    VeiculoResponse Veiculo,
    OrcamentoResponse Orcamento,
    IReadOnlyList<HistoricoStatusResponse> Historico,
    DateTimeOffset AbertaEm,
    DateTimeOffset? InicioExecucao,
    DateTimeOffset? FimExecucao,
    DateTimeOffset? EntregueEm,
    double? TempoExecucaoMinutos);

public static class OrdemDeServicoPresenter
{
    public static OrdemDeServicoResponse Apresentar(OrdemDeServicoDetalhada detalhada)
    {
        var ordem = detalhada.Ordem;
        return new OrdemDeServicoResponse(
            ordem.Id,
            ordem.Numero,
            ordem.Status,
            ordem.Resultado,
            ordem.DescricaoProblema,
            ClientePresenter.Apresentar(detalhada.Cliente),
            VeiculoPresenter.Apresentar(detalhada.Veiculo),
            ApresentarOrcamento(ordem),
            ApresentarHistorico(ordem),
            ordem.AbertaEm,
            ordem.InicioExecucao,
            ordem.FimExecucao,
            ordem.EntregueEm,
            ordem.TempoDeExecucao?.TotalMinutes);
    }

    public static StatusDaOrdemResponse ApresentarStatus(OrdemDeServico ordem) => new(ordem.Numero, ordem.Status);

    public static IReadOnlyList<OrdemDeServicoResumoResponse> ApresentarResumos(IEnumerable<OrdemDeServico> ordens) =>
        ordens.Select(o => new OrdemDeServicoResumoResponse(o.Id, o.Numero, o.Status, o.ClienteId, o.VeiculoId,
            o.AbertaEm, o.Orcamento.Total.Valor)).ToList();

    public static OrcamentoResponse ApresentarOrcamento(OrdemDeServico ordem) => new(
        ordem.Orcamento.Versao,
        ordem.Orcamento.TotalServicos.Valor,
        ordem.Orcamento.TotalPecas.Valor,
        ordem.Orcamento.Total.Valor,
        ordem.Orcamento.Situacao,
        ordem.Orcamento.EnviadoEm,
        ordem.Orcamento.DecididoEm,
        ordem.Orcamento.MotivoRecusa,
        ordem.Servicos.Select(s => new ItemServicoResponse(s.Id, s.ServicoId, s.Nome, s.Preco.Valor)).ToList(),
        ordem.Pecas.Select(p => new ItemPecaResponse(p.Id, p.PecaId, p.Nome, p.Quantidade, p.PrecoUnitario.Valor,
            p.Subtotal.Valor)).ToList());

    private static List<HistoricoStatusResponse> ApresentarHistorico(OrdemDeServico ordem) =>
        ordem.Historico.OrderBy(h => h.OcorridoEm)
            .Select(h => new HistoricoStatusResponse(h.De, h.Para, h.OcorridoEm)).ToList();
}

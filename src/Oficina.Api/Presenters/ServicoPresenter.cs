using Oficina.Domain.Catalogo;

namespace Oficina.Api.Presenters;

public sealed record ServicoResponse(Guid Id, string Nome, string? Descricao, decimal PrecoMaoDeObra,
    int TempoEstimadoMinutos, bool Ativo);

public static class ServicoPresenter
{
    public static ServicoResponse Apresentar(Servico s) =>
        new(s.Id, s.Nome, s.Descricao, s.PrecoMaoDeObra.Valor, s.TempoEstimadoMinutos, s.Ativo);

    public static IReadOnlyList<ServicoResponse> Apresentar(IEnumerable<Servico> servicos) =>
        servicos.Select(Apresentar).ToList();
}

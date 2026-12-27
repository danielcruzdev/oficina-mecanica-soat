using Oficina.Application.Relatorios;

namespace Oficina.Api.Presenters;

/// <param name="Quantidade">OS consideradas (execução iniciada e finalizada no período).</param>
public sealed record TempoMedioExecucaoResponse(int Quantidade, double? MediaMinutos, double? MinimoMinutos,
    double? MaximoMinutos);

public static class RelatorioPresenter
{
    public static TempoMedioExecucaoResponse Apresentar(TempoMedioExecucao t) =>
        new(t.Quantidade, t.MediaMinutos, t.MinimoMinutos, t.MaximoMinutos);
}

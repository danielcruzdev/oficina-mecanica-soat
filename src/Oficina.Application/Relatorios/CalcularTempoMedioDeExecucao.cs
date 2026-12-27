using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.Relatorios;

/// <param name="Quantidade">OS consideradas (execução iniciada e finalizada no período).</param>
public sealed record TempoMedioExecucao(int Quantidade, double? MediaMinutos, double? MinimoMinutos,
    double? MaximoMinutos);

/// <summary>Tempo de execução = do início da execução (aprovação) até a finalização.</summary>
public sealed class CalcularTempoMedioDeExecucao(IOrdemDeServicoRepository ordens)
{
    public async Task<TempoMedioExecucao> ExecutarAsync(DateTimeOffset? de, DateTimeOffset? ate, Guid? servicoId,
        CancellationToken ct = default)
    {
        var minutos = (await ordens.ListarExecutadasAsync(de, ate, servicoId, ct))
            .Select(o => o.TempoDeExecucao!.Value.TotalMinutes)
            .ToList();

        return minutos.Count == 0
            ? new TempoMedioExecucao(0, null, null, null)
            : new TempoMedioExecucao(minutos.Count, Math.Round(minutos.Average(), 2), minutos.Min(), minutos.Max());
    }
}

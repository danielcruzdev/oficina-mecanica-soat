using Oficina.Application.Comum;
using Oficina.Domain.Comum;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.OrdensDeServico;

public enum DecisaoDoOrcamento
{
    Aprovado,
    Recusado
}

/// <param name="Decisao">Anulável para que a falta do campo seja um erro, e não uma aprovação.</param>
public sealed record DecidirOrcamentoRequest(string NumeroOS, DecisaoDoOrcamento? Decisao, string? Motivo);

/// <summary>
/// Decisão recebida de um sistema externo, que conhece a OS pelo número.
/// As regras são as mesmas de quando o cliente decide pela API.
/// </summary>
public sealed class DecidirOrcamento(
    IOrdemDeServicoRepository ordens,
    AprovarOrcamento aprovar,
    RecusarOrcamento recusar)
{
    /// <summary>No histórico da OS, o usuário vazio indica que a decisão veio de um sistema externo.</summary>
    public static readonly Guid UsuarioExterno = Guid.Empty;

    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(DecidirOrcamentoRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroOS))
            throw new DadoInvalidoException("Número da OS é obrigatório.");

        var ordem = await ordens.ObterPorNumeroAsync(request.NumeroOS.Trim(), ct)
            ?? throw new NaoEncontradoException("Ordem de serviço não encontrada.");

        return request.Decisao switch
        {
            DecisaoDoOrcamento.Aprovado => await aprovar.ExecutarAsync(ordem.Id, ordem.ClienteId, UsuarioExterno, ct),
            DecisaoDoOrcamento.Recusado => await recusar.ExecutarAsync(ordem.Id, ordem.ClienteId, UsuarioExterno,
                new RecusarOrcamentoRequest(request.Motivo), ct),
            _ => throw new DadoInvalidoException("Decisão deve ser Aprovado ou Recusado.")
        };
    }
}

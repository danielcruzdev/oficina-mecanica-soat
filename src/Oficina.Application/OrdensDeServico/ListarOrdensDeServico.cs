using Oficina.Application.Comum;
using Oficina.Domain.Clientes;
using Oficina.Domain.OrdensDeServico;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.OrdensDeServico;

public sealed record ListarOrdensDeServicoRequest(
    StatusOS? Status = null,
    string? Documento = null,
    string? Placa = null,
    DateTimeOffset? De = null,
    DateTimeOffset? Ate = null,
    int? Pagina = null,
    int? TamanhoPagina = null);

/// <summary>Sem status, lista só as OS em andamento, priorizadas (EmExecucao > AguardandoAprovacao > ...).</summary>
public sealed class ListarOrdensDeServico(IOrdemDeServicoRepository ordens)
{
    public Task<IReadOnlyList<OrdemDeServico>> ExecutarAsync(ListarOrdensDeServicoRequest request,
        CancellationToken ct = default)
    {
        var (pagina, tamanho) = Paginacao.Normalizar(request.Pagina, request.TamanhoPagina);
        var filtro = new FiltroOrdensDeServico(
            request.Status,
            string.IsNullOrWhiteSpace(request.Documento) ? null : Documento.Criar(request.Documento),
            string.IsNullOrWhiteSpace(request.Placa) ? null : Placa.Criar(request.Placa),
            request.De,
            request.Ate,
            pagina,
            tamanho);

        return ordens.ListarAsync(filtro, ct);
    }
}

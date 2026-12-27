using Microsoft.OpenApi;
using Oficina.Api.Configuracao;
using Oficina.Api.Presenters;
using Oficina.Application.OrdensDeServico;

namespace Oficina.Api.Endpoints;

/// <summary>Notificações recebidas de sistemas externos, autenticadas pelo token de integração (não por JWT).</summary>
public static class IntegracaoEndpoints
{
    public static void MapIntegracoes(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/integracoes").WithTags("Integrações")
            .RequireAuthorization(Politicas.Integracao)
            .AddOpenApiOperationTransformer((operacao, contexto, _) =>
            {
                operacao.Security =
                [
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(AutenticacaoDeIntegracao.Esquema, contexto.Document)] = []
                    }
                ];
                return Task.CompletedTask;
            });

        grupo.MapPost("/orcamentos/decisao", async (DecidirOrcamentoRequest request, DecidirOrcamento casoDeUso,
                CancellationToken ct) =>
                OrdemDeServicoPresenter.ApresentarStatus((await casoDeUso.ExecutarAsync(request, ct)).Ordem))
            .WithSummary("Recebe a aprovação ou a recusa do orçamento vinda de um sistema externo");
    }
}

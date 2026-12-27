using System.Security.Claims;
using Oficina.Api.Configuracao;
using Oficina.Api.Presenters;
using Oficina.Application.OrdensDeServico;
using Oficina.Application.Relatorios;

namespace Oficina.Api.Endpoints;

/// <summary>
/// Não existe endpoint "mudar status": o status muda como consequência de cada ação de negócio.
/// </summary>
public static class OrdemDeServicoEndpoints
{
    public static void MapOrdensDeServico(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/ordens-servico").WithTags("Ordens de serviço")
            .RequireAuthorization(Politicas.Funcionario);

        grupo.MapPost("/", async (AbrirOrdemDeServicoRequest request, AbrirOrdemDeServico casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
        {
            var os = OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(request, u.UsuarioId(), ct));
            return TypedResults.Created($"/api/v1/ordens-servico/{os.Id}", os);
        }).RequireAuthorization(Politicas.Atendimento)
            .WithSummary("Abre a OS com cliente, veículo, serviços e peças. Cliente e veículo novos são cadastrados na hora");

        grupo.MapGet("/", async ([AsParameters] ListarOrdensDeServicoRequest request, ListarOrdensDeServico casoDeUso,
                CancellationToken ct) =>
                OrdemDeServicoPresenter.ApresentarResumos(await casoDeUso.ExecutarAsync(request, ct)))
            .WithSummary("Lista OS priorizadas: EmExecucao > AguardandoAprovacao > EmDiagnostico > Recebida, " +
                         "mais antigas primeiro. Finalizada/Entregue só com filtro de status.");

        grupo.MapGet("/{id:guid}", async (Guid id, ObterOrdemDeServico casoDeUso, CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, ct)));

        grupo.MapGet("/{id:guid}/status", async (Guid id, ConsultarStatusDaOrdem casoDeUso, CancellationToken ct) =>
                OrdemDeServicoPresenter.ApresentarStatus(await casoDeUso.ExecutarAsync(id, ct)))
            .WithSummary("Consulta só o status atual da OS");

        grupo.MapPost("/{id:guid}/diagnostico", async (Guid id, IniciarDiagnostico casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.UsuarioId(), ct)))
            .RequireAuthorization(Politicas.Oficina);

        grupo.MapPost("/{id:guid}/servicos", async (Guid id, AdicionarServicoRequest request,
            AdicionarServicoNaOrdem casoDeUso, CancellationToken ct) =>
            OrdemDeServicoPresenter.ApresentarOrcamento(await casoDeUso.ExecutarAsync(id, request, ct)))
            .RequireAuthorization(Politicas.Oficina);

        grupo.MapDelete("/{id:guid}/servicos/{itemId:guid}", async (Guid id, Guid itemId,
            RemoverServicoDaOrdem casoDeUso, CancellationToken ct) =>
            OrdemDeServicoPresenter.ApresentarOrcamento(await casoDeUso.ExecutarAsync(id, itemId, ct)))
            .RequireAuthorization(Politicas.Oficina);

        grupo.MapPost("/{id:guid}/pecas", async (Guid id, AdicionarPecaRequest request,
            AdicionarPecaNaOrdem casoDeUso, CancellationToken ct) =>
            OrdemDeServicoPresenter.ApresentarOrcamento(await casoDeUso.ExecutarAsync(id, request, ct)))
            .RequireAuthorization(Politicas.Oficina);

        grupo.MapDelete("/{id:guid}/pecas/{itemId:guid}", async (Guid id, Guid itemId,
            RemoverPecaDaOrdem casoDeUso, CancellationToken ct) =>
            OrdemDeServicoPresenter.ApresentarOrcamento(await casoDeUso.ExecutarAsync(id, itemId, ct)))
            .RequireAuthorization(Politicas.Oficina);

        grupo.MapGet("/{id:guid}/orcamento", async (Guid id, ObterOrcamento casoDeUso, CancellationToken ct) =>
            OrdemDeServicoPresenter.ApresentarOrcamento(await casoDeUso.ExecutarAsync(id, ct)));

        grupo.MapPost("/{id:guid}/orcamento/envio", async (Guid id, EnviarOrcamento casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.UsuarioId(), ct)))
            .RequireAuthorization(Politicas.Atendimento);

        grupo.MapPost("/{id:guid}/execucao/finalizacao", async (Guid id, FinalizarExecucao casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.UsuarioId(), ct)))
            .RequireAuthorization(Politicas.Oficina);

        grupo.MapPost("/{id:guid}/entrega", async (Guid id, RegistrarEntrega casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.UsuarioId(), ct)))
            .RequireAuthorization(Politicas.Atendimento);
    }

    public static void MapRelatorios(this IEndpointRouteBuilder api)
    {
        api.MapGroup("/relatorios").WithTags("Relatórios")
            .RequireAuthorization(Politicas.Administrador)
            .MapGet("/tempo-medio-execucao", async (DateTimeOffset? de, DateTimeOffset? ate, Guid? servicoId,
                CalcularTempoMedioDeExecucao casoDeUso, CancellationToken ct) =>
                RelatorioPresenter.Apresentar(await casoDeUso.ExecutarAsync(de, ate, servicoId, ct)))
            .WithSummary("Tempo médio, mínimo e máximo de execução (em minutos) das OS finalizadas no período");
    }
}

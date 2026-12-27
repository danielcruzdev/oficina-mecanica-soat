using System.Security.Claims;
using Oficina.Api.Configuracao;
using Oficina.Api.Presenters;
using Oficina.Application.Identidade;
using Oficina.Application.OrdensDeServico;

namespace Oficina.Api.Endpoints;

public static class AcessoEndpoints
{
    public static void MapAutenticacao(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/auth").WithTags("Autenticação")
            .AllowAnonymous()
            .RequireRateLimiting(Politicas.LimiteLogin);

        grupo.MapPost("/login", (LoginRequest request, AutenticarFuncionario casoDeUso, CancellationToken ct) =>
                casoDeUso.ExecutarAsync(request, ct))
            .WithSummary("Login de funcionário (Administrador, Atendente, Mecânico)");

        grupo.MapPost("/clientes/login", (LoginClienteRequest request, AutenticarCliente casoDeUso, CancellationToken ct) =>
                casoDeUso.ExecutarAsync(request, ct))
            .WithSummary("Login do cliente com CPF/CNPJ e senha");
    }

    /// <summary>API do cliente: sempre filtrada pelo cliente_id do token (OWASP API1 - BOLA).</summary>
    public static void MapAreaDoCliente(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/me/ordens-servico").WithTags("Área do cliente")
            .RequireAuthorization(Politicas.Cliente);

        grupo.MapGet("/", async (ListarOrdensDoCliente casoDeUso, ClaimsPrincipal u, CancellationToken ct) =>
            OrdemDeServicoPresenter.ApresentarResumos(await casoDeUso.ExecutarAsync(u.ClienteId(), ct)));

        grupo.MapGet("/{id:guid}", async (Guid id, ObterOrdemDoCliente casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.ClienteId(), ct)));

        grupo.MapPost("/{id:guid}/orcamento/aprovacao", async (Guid id, AprovarOrcamento casoDeUso, ClaimsPrincipal u,
            CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.ClienteId(), u.UsuarioId(), ct)));

        grupo.MapPost("/{id:guid}/orcamento/recusa", async (Guid id, RecusarOrcamentoRequest? request,
            RecusarOrcamento casoDeUso, ClaimsPrincipal u, CancellationToken ct) =>
            OrdemDeServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, u.ClienteId(), u.UsuarioId(),
                request ?? new RecusarOrcamentoRequest(null), ct)));
    }
}

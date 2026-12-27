using Oficina.Api.Configuracao;
using Oficina.Api.Presenters;
using Oficina.Application.Catalogo;
using Oficina.Application.Estoque;

namespace Oficina.Api.Endpoints;

/// <summary>Leitura para todos os funcionários; cadastro e movimentação de estoque só para o Administrador.</summary>
public static class CatalogoEstoqueEndpoints
{
    public static void MapServicos(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/servicos").WithTags("Serviços")
            .RequireAuthorization(Politicas.Funcionario);

        grupo.MapGet("/", async (ListarServicos casoDeUso, int? pagina, int? tamanhoPagina,
            CancellationToken ct) =>
            ServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(pagina, tamanhoPagina, ct)));

        grupo.MapGet("/{id:guid}", async (Guid id, ObterServico casoDeUso, CancellationToken ct) =>
            ServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, ct)));

        grupo.MapPost("/", async (ServicoRequest request, CriarServico casoDeUso, CancellationToken ct) =>
        {
            var servico = ServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(request, ct));
            return TypedResults.Created($"/api/v1/servicos/{servico.Id}", servico);
        }).RequireAuthorization(Politicas.Administrador);

        grupo.MapPut("/{id:guid}", async (Guid id, ServicoRequest request, AtualizarServico casoDeUso,
            CancellationToken ct) =>
            ServicoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, request, ct)))
            .RequireAuthorization(Politicas.Administrador);

        grupo.MapDelete("/{id:guid}", async (Guid id, RemoverServico casoDeUso, CancellationToken ct) =>
        {
            await casoDeUso.ExecutarAsync(id, ct);
            return TypedResults.NoContent();
        }).RequireAuthorization(Politicas.Administrador);
    }

    public static void MapPecas(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/pecas").WithTags("Peças e insumos")
            .RequireAuthorization(Politicas.Funcionario);

        grupo.MapGet("/", async (ListarPecas casoDeUso, int? pagina, int? tamanhoPagina,
            CancellationToken ct) =>
            PecaPresenter.Apresentar(await casoDeUso.ExecutarAsync(pagina, tamanhoPagina, ct)));

        grupo.MapGet("/{id:guid}", async (Guid id, ObterPeca casoDeUso, CancellationToken ct) =>
            PecaPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, ct)));

        grupo.MapPost("/", async (CriarPecaRequest request, CriarPeca casoDeUso, CancellationToken ct) =>
        {
            var peca = PecaPresenter.Apresentar(await casoDeUso.ExecutarAsync(request, ct));
            return TypedResults.Created($"/api/v1/pecas/{peca.Id}", peca);
        }).RequireAuthorization(Politicas.Administrador);

        grupo.MapPut("/{id:guid}", async (Guid id, AtualizarPecaRequest request, AtualizarPeca casoDeUso,
            CancellationToken ct) =>
            PecaPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, request, ct)))
            .RequireAuthorization(Politicas.Administrador);

        grupo.MapDelete("/{id:guid}", async (Guid id, RemoverPeca casoDeUso, CancellationToken ct) =>
        {
            await casoDeUso.ExecutarAsync(id, ct);
            return TypedResults.NoContent();
        }).RequireAuthorization(Politicas.Administrador);

        grupo.MapPost("/{id:guid}/entradas", async (Guid id, EntradaEstoqueRequest request,
            RegistrarEntradaDeEstoque casoDeUso, CancellationToken ct) =>
            PecaPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, request, ct)))
            .RequireAuthorization(Politicas.Administrador);
    }
}

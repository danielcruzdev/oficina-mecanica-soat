using Oficina.Api.Configuracao;
using Oficina.Api.Presenters;
using Oficina.Application.Clientes;
using Oficina.Application.Veiculos;

namespace Oficina.Api.Endpoints;

public static class CadastrosEndpoints
{
    public static void MapClientes(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/clientes").WithTags("Clientes")
            .RequireAuthorization(Politicas.Atendimento);

        grupo.MapGet("/", async (ListarClientes casoDeUso, int? pagina, int? tamanhoPagina,
            CancellationToken ct) =>
            ClientePresenter.Apresentar(await casoDeUso.ExecutarAsync(pagina, tamanhoPagina, ct)));

        grupo.MapGet("/{id:guid}", async (Guid id, ObterCliente casoDeUso, CancellationToken ct) =>
            ClientePresenter.Apresentar(await casoDeUso.ExecutarAsync(id, ct)));

        grupo.MapGet("/documento/{documento}", async (string documento, ObterClientePorDocumento casoDeUso,
            CancellationToken ct) =>
            ClientePresenter.Apresentar(await casoDeUso.ExecutarAsync(documento, ct)));

        grupo.MapPost("/", async (CriarClienteRequest request, CriarCliente casoDeUso, CancellationToken ct) =>
        {
            var cliente = ClientePresenter.Apresentar(await casoDeUso.ExecutarAsync(request, ct));
            return TypedResults.Created($"/api/v1/clientes/{cliente.Id}", cliente);
        });

        grupo.MapPut("/{id:guid}", async (Guid id, AtualizarClienteRequest request, AtualizarCliente casoDeUso,
            CancellationToken ct) =>
            ClientePresenter.Apresentar(await casoDeUso.ExecutarAsync(id, request, ct)));

        grupo.MapDelete("/{id:guid}", async (Guid id, RemoverCliente casoDeUso, CancellationToken ct) =>
        {
            await casoDeUso.ExecutarAsync(id, ct);
            return TypedResults.NoContent();
        });
    }

    public static void MapVeiculos(this IEndpointRouteBuilder api)
    {
        var grupo = api.MapGroup("/veiculos").WithTags("Veículos")
            .RequireAuthorization(Politicas.Atendimento);

        grupo.MapGet("/", async (ListarVeiculos casoDeUso, Guid? clienteId, int? pagina, int? tamanhoPagina,
            CancellationToken ct) =>
            VeiculoPresenter.Apresentar(await casoDeUso.ExecutarAsync(clienteId, pagina, tamanhoPagina, ct)));

        grupo.MapGet("/{id:guid}", async (Guid id, ObterVeiculo casoDeUso, CancellationToken ct) =>
            VeiculoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, ct)));

        grupo.MapPost("/", async (CriarVeiculoRequest request, CriarVeiculo casoDeUso, CancellationToken ct) =>
        {
            var veiculo = VeiculoPresenter.Apresentar(await casoDeUso.ExecutarAsync(request, ct));
            return TypedResults.Created($"/api/v1/veiculos/{veiculo.Id}", veiculo);
        });

        grupo.MapPut("/{id:guid}", async (Guid id, AtualizarVeiculoRequest request, AtualizarVeiculo casoDeUso,
            CancellationToken ct) =>
            VeiculoPresenter.Apresentar(await casoDeUso.ExecutarAsync(id, request, ct)));

        grupo.MapDelete("/{id:guid}", async (Guid id, RemoverVeiculo casoDeUso, CancellationToken ct) =>
        {
            await casoDeUso.ExecutarAsync(id, ct);
            return TypedResults.NoContent();
        });
    }
}

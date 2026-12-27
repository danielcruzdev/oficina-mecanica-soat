using Oficina.Application.Identidade;
using Oficina.Application.OrdensDeServico;

namespace Oficina.Api.Configuracao;

public static class CasosDeUso
{
    /// <summary>Convenção: toda classe da Application com o método ExecutarAsync é um caso de uso.</summary>
    public static IServiceCollection AddCasosDeUso(this IServiceCollection services)
    {
        var casosDeUso = typeof(AbrirOrdemDeServico).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetMethod("ExecutarAsync") is not null);
        foreach (var casoDeUso in casosDeUso)
            services.AddScoped(casoDeUso);

        services.AddScoped<DetalhamentoDaOrdem>();
        services.AddScoped<VerificacaoDeCredenciais>();
        return services;
    }
}

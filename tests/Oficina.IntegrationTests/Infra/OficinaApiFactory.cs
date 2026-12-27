using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Oficina.IntegrationTests.Infra;

/// <summary>Sobe a API real contra um PostgreSQL e um Mailpit (caixa de e-mail) em contêineres.</summary>
public sealed class OficinaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TokenDeIntegracao = "token-usado-somente-nos-testes-de-integracao-0123456789";

    private const int PortaSmtp = 1025;
    private const int PortaWeb = 8025;

    private readonly PostgreSqlContainer _banco = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private readonly IContainer _email = new ContainerBuilder("axllent/mailpit:v1.35.1")
        .WithPortBinding(PortaSmtp, assignRandomHostPort: true)
        .WithPortBinding(PortaWeb, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(PortaWeb).ForPath("/readyz")))
        .Build();

    public Uri CaixaDeEmail => new($"http://{_email.Hostname}:{_email.GetMappedPublicPort(PortaWeb)}");

    public Task InitializeAsync() => Task.WhenAll(_banco.StartAsync(), _email.StartAsync());

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _banco.DisposeAsync();
        await _email.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Oficina", _banco.GetConnectionString());
        builder.UseSetting("Jwt:Key", "chave-usada-somente-nos-testes-de-integracao-0123456789");
        builder.UseSetting("RateLimit:LoginPorMinuto", "10000");
        builder.UseSetting("Integracao:Token", TokenDeIntegracao);
        builder.UseSetting("Smtp:Host", _email.Hostname);
        builder.UseSetting("Smtp:Port", _email.GetMappedPublicPort(PortaSmtp).ToString());
    }
}

[CollectionDefinition(Nome)]
public sealed class ApiCollection : ICollectionFixture<OficinaApiFactory>
{
    public const string Nome = "api";
}

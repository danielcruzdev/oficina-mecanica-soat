using System.Net;
using System.Net.Http.Json;
using Oficina.Api.Presenters;
using Oficina.Application.OrdensDeServico;
using Oficina.Domain.OrdensDeServico;
using Oficina.IntegrationTests.Infra;

namespace Oficina.IntegrationTests;

[Collection(ApiCollection.Nome)]
public class ApisDaFase2Tests(OficinaApiFactory factory)
{
    private const string RotaDecisao = "/api/v1/integracoes/orcamentos/decisao";

    private readonly ApiTeste _api = new(factory);

    [Fact]
    public async Task Abertura_completa_cadastra_cliente_e_veiculo_e_inclui_os_itens()
    {
        var peca = await _api.NovaPeca(saldo: 5, preco: 35m);
        var servico = await _api.ServicoDoSeed();
        var cpf = ApiTeste.GerarCpf();

        var resposta = await (await _api.Atendente()).PostAsJsonAsync("/api/v1/ordens-servico", new
        {
            documentoCliente = cpf,
            cliente = new { nome = "Maria Souza", email = NovoEmail(), telefone = "11999990000" },
            veiculo = new { placa = ApiTeste.GerarPlaca(), marca = "Volkswagen", modelo = "Gol", ano = 2020 },
            descricaoProblema = "Barulho ao frear",
            servicos = new[] { new { servicoId = servico.Id } },
            pecas = new[] { new { pecaId = peca.Id, quantidade = 2 } }
        });

        var os = await ApiTeste.Ler<OrdemDeServicoResponse>(resposta, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, os.Id);
        Assert.StartsWith("OS-", os.Numero);
        Assert.Equal(StatusOS.Recebida, os.Status);
        Assert.Equal("Maria Souza", os.Cliente.Nome);
        Assert.Equal(servico.PrecoMaoDeObra + 2 * 35m, os.Orcamento.Total);
        Assert.Equal(5, (await _api.Peca(peca.Id)).Saldo);
    }

    [Fact]
    public async Task Abertura_sem_estoque_retorna_422_e_nao_cadastra_nem_o_cliente()
    {
        var peca = await _api.NovaPeca(saldo: 1);
        var cpf = ApiTeste.GerarCpf();
        var atendente = await _api.Atendente();

        var resposta = await atendente.PostAsJsonAsync("/api/v1/ordens-servico", new AbrirOrdemDeServicoRequest(cpf,
            new VeiculoDaOrdemRequest(ApiTeste.GerarPlaca(), "VW", "Gol", 2020), "Revisão",
            new ClienteDaOrdemRequest("Maria Souza", null, null), Pecas: [new AdicionarPecaRequest(peca.Id, 2)]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await atendente.GetAsync($"/api/v1/clientes/documento/{cpf}")).StatusCode);
    }

    [Fact]
    public async Task Status_devolve_numero_e_status()
    {
        var (os, _) = await OsAguardandoAprovacao();
        var mecanico = await _api.Mecanico();

        var status = await ApiTeste.Ler<StatusDaOrdemResponse>(await mecanico.GetAsync($"/api/v1/ordens-servico/{os.Id}/status"));

        Assert.Equal(new StatusDaOrdemResponse(os.Numero, StatusOS.AguardandoAprovacao), status);
        Assert.Equal(HttpStatusCode.NotFound,
            (await mecanico.GetAsync($"/api/v1/ordens-servico/{Guid.NewGuid()}/status")).StatusCode);
    }

    [Fact]
    public async Task Sistema_externo_aprova_uma_vez_e_a_repeticao_retorna_409()
    {
        var (os, pecaId) = await OsAguardandoAprovacao();
        var externo = _api.SistemaExterno();
        var aprovacao = new { numeroOS = os.Numero, decisao = "Aprovado" };

        var aprovada = await ApiTeste.Ler<StatusDaOrdemResponse>(await externo.PostAsJsonAsync(RotaDecisao, aprovacao));
        var repetida = await externo.PostAsJsonAsync(RotaDecisao, aprovacao);

        Assert.Equal(new StatusDaOrdemResponse(os.Numero, StatusOS.EmExecucao), aprovada);
        Assert.Equal(HttpStatusCode.Conflict, repetida.StatusCode);
        Assert.Equal(3, (await _api.Peca(pecaId)).Saldo);
    }

    [Fact]
    public async Task Sistema_externo_recusa_com_motivo()
    {
        var (os, pecaId) = await OsAguardandoAprovacao();

        await ApiTeste.Ler<StatusDaOrdemResponse>(await _api.SistemaExterno()
            .PostAsJsonAsync(RotaDecisao, new { numeroOS = os.Numero, decisao = "Recusado", motivo = "Caro" }));

        var depois = await ApiTeste.Ler<OrdemDeServicoResponse>(
            await (await _api.Atendente()).GetAsync($"/api/v1/ordens-servico/{os.Id}"));
        Assert.Equal(StatusOS.Finalizada, depois.Status);
        Assert.Equal("Caro", depois.Orcamento.MotivoRecusa);
        Assert.Equal(5, (await _api.Peca(pecaId)).Saldo);
    }

    [Fact]
    public async Task Decisao_externa_so_aceita_o_token_de_integracao()
    {
        var (os, _) = await OsAguardandoAprovacao();
        var decisao = new { numeroOS = os.Numero, decisao = "Aprovado" };

        HttpClient[] semAcesso = [_api.Anonimo(), _api.SistemaExterno("token-errado"), await _api.Admin()];
        foreach (var client in semAcesso)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(RotaDecisao, decisao)).StatusCode);

        // E o token de integração não abre o restante da API.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.SistemaExterno().GetAsync("/api/v1/ordens-servico")).StatusCode);
    }

    [Theory]
    [InlineData("""{ "numeroOS": "OS-1999-000001", "decisao": "Aprovado" }""", HttpStatusCode.NotFound)]
    [InlineData("""{ "numeroOS": "OS-1999-000001", "decisao": "Talvez" }""", HttpStatusCode.BadRequest)]
    [InlineData("""{ "decisao": "Aprovado" }""", HttpStatusCode.BadRequest)]
    public async Task Decisao_externa_invalida(string corpo, HttpStatusCode esperado)
    {
        var resposta = await _api.SistemaExterno().PostAsync(RotaDecisao,
            new StringContent(corpo, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(esperado, resposta.StatusCode);
    }

    [Fact]
    public async Task Decisao_externa_sem_o_campo_decisao_retorna_400_e_nao_aprova()
    {
        var (os, _) = await OsAguardandoAprovacao();

        var resposta = await _api.SistemaExterno().PostAsJsonAsync(RotaDecisao, new { numeroOS = os.Numero });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var status = await ApiTeste.Ler<StatusDaOrdemResponse>(
            await (await _api.Mecanico()).GetAsync($"/api/v1/ordens-servico/{os.Id}/status"));
        Assert.Equal(StatusOS.AguardandoAprovacao, status.Status);
    }

    [Fact]
    public async Task Cliente_recebe_um_email_na_abertura_e_em_cada_mudanca_de_status()
    {
        var email = NovoEmail();
        var (os, _) = await OsAguardandoAprovacao(email);
        await _api.SistemaExterno().PostAsJsonAsync(RotaDecisao, new { numeroOS = os.Numero, decisao = "Aprovado" });
        await (await _api.Mecanico()).PostAsync($"/api/v1/ordens-servico/{os.Id}/execucao/finalizacao", null);
        await (await _api.Atendente()).PostAsync($"/api/v1/ordens-servico/{os.Id}/entrega", null);

        var emails = await _api.Emails(email);

        string[] status = ["Recebida", "Em diagnóstico", "Aguardando aprovação", "Em execução", "Finalizada", "Entregue"];
        Assert.Equal(status.Select(s => $"{os.Numero}: {s}"), emails.Select(e => e.Subject));
        Assert.Contains("Valor do orçamento: R$ 1.120,00", emails[2].Text);
        Assert.Single(emails, e => e.Text.Contains("R$"));
    }

    [Fact]
    public async Task Falha_no_envio_do_email_nao_impede_a_abertura()
    {
        // O domínio só exige o "@"; o endereço incompleto é recusado na hora do envio.
        var (cliente, _) = await _api.NovoCliente("incompleto@");

        var resposta = await (await _api.Atendente()).PostAsJsonAsync("/api/v1/ordens-servico",
            new AbrirOrdemDeServicoRequest(cliente.Documento,
                new VeiculoDaOrdemRequest(ApiTeste.GerarPlaca(), "VW", "Gol", 2020), "Revisão"));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }

    private static string NovoEmail() => $"{Guid.NewGuid():N}@email.com";

    /// <summary>Orçamento de 1.120,00: serviço de 120,00 + 2 peças de 500,00, com saldo 5.</summary>
    private async Task<(OrdemDeServicoResponse Os, Guid PecaId)> OsAguardandoAprovacao(string email = "teste@email.com")
    {
        var peca = await _api.NovaPeca(saldo: 5, preco: 500m);
        var (cliente, _) = await _api.NovoCliente(email);
        return (await _api.OsAguardandoAprovacao(cliente, peca.Id, quantidade: 2), peca.Id);
    }
}

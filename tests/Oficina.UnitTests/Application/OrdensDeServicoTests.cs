using NSubstitute;
using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Application.OrdensDeServico;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Clientes;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;
using Oficina.Domain.OrdensDeServico;
using Oficina.Domain.Veiculos;

namespace Oficina.UnitTests.Application;

public class OrdensDeServicoTests
{
    private static readonly Guid Usuario = Guid.NewGuid();

    private readonly IOrdemDeServicoRepository _ordens = Substitute.For<IOrdemDeServicoRepository>();
    private readonly IClienteRepository _clientes = Substitute.For<IClienteRepository>();
    private readonly IVeiculoRepository _veiculos = Substitute.For<IVeiculoRepository>();
    private readonly IServicoRepository _servicos = Substitute.For<IServicoRepository>();
    private readonly IPecaRepository _pecas = Substitute.For<IPecaRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly INotificadorDeCliente _notificador = Substitute.For<INotificadorDeCliente>();

    private readonly Cliente _cliente = new(Documento.Criar("52998224725"), "Maria", null, null);
    private readonly Veiculo _veiculo;
    private readonly Servico _servico = new("Alinhamento", null, Dinheiro.Criar(120m), 45);
    private readonly Peca _peca = new("FLT-001", "Filtro", TipoItem.Peca, "un", Dinheiro.Criar(35m), 1, 5, DateTimeOffset.UtcNow);

    public OrdensDeServicoTests()
    {
        _veiculo = new Veiculo(_cliente.Id, Placa.Criar("ABC1D23"), "VW", "Gol", 2020);
        _clientes.ObterPorDocumentoAsync(_cliente.Documento, Arg.Any<CancellationToken>()).Returns(_cliente);
        _clientes.ObterPorIdAsync(_cliente.Id, Arg.Any<CancellationToken>()).Returns(_cliente);
        _veiculos.ObterPorIdAsync(_veiculo.Id, Arg.Any<CancellationToken>()).Returns(_veiculo);
        _servicos.ObterPorIdAsync(_servico.Id, Arg.Any<CancellationToken>()).Returns(_servico);
        _pecas.ObterPorIdAsync(_peca.Id, Arg.Any<CancellationToken>()).Returns(_peca);
        _pecas.ObterPorIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns([_peca]);
        _ordens.ProximoSequencialAsync(Arg.Any<CancellationToken>()).Returns(123L);
    }

    private DetalhamentoDaOrdem Detalhamento => new(_clientes, _veiculos);
    private AbrirOrdemDeServico Abrir => new(_ordens, _clientes, _veiculos, _servicos, _pecas, _uow, _notificador, TimeProvider.System);
    private ObterOrdemDeServico Obter => new(_ordens, Detalhamento);
    private ObterOrdemDoCliente ObterDoCliente => new(_ordens, Detalhamento);
    private ListarOrdensDoCliente ListarDoCliente => new(_ordens);
    private ObterOrcamento ObterOrcamento => new(_ordens);
    private AdicionarServicoNaOrdem AdicionarServico => new(_ordens, _servicos, _uow);
    private RemoverServicoDaOrdem RemoverServico => new(_ordens, _uow);
    private AdicionarPecaNaOrdem AdicionarPeca => new(_ordens, _pecas, _uow);
    private RemoverPecaDaOrdem RemoverPeca => new(_ordens, _uow);
    private IniciarDiagnostico IniciarDiagnostico => new(_ordens, Detalhamento, _uow, _notificador, TimeProvider.System);
    private EnviarOrcamento EnviarOrcamento => new(_ordens, Detalhamento, _uow, _notificador, TimeProvider.System);
    private AprovarOrcamento AprovarOrcamento => new(_ordens, _pecas, Detalhamento, _uow, _notificador, TimeProvider.System);
    private RecusarOrcamento RecusarOrcamento => new(_ordens, Detalhamento, _uow, _notificador, TimeProvider.System);
    private FinalizarExecucao FinalizarExecucao => new(_ordens, Detalhamento, _uow, _notificador, TimeProvider.System);
    private DecidirOrcamento DecidirOrcamento => new(_ordens, AprovarOrcamento, RecusarOrcamento);
    private ConsultarStatusDaOrdem ConsultarStatus => new(_ordens);
    private RegistrarEntrega RegistrarEntrega => new(_ordens, Detalhamento, _uow, _notificador, TimeProvider.System);

    private OrdemDeServico NovaOs()
    {
        var os = OrdemDeServico.Abrir("OS-2026-000001", _cliente.Id, _veiculo.Id, "Barulho", Usuario, DateTimeOffset.UtcNow);
        _ordens.ObterPorIdAsync(os.Id, Arg.Any<CancellationToken>()).Returns(os);
        _ordens.ObterPorNumeroAsync(os.Numero, Arg.Any<CancellationToken>()).Returns(os);
        return os;
    }

    private OrdemDeServico OsAguardandoAprovacao(int quantidadePeca = 2)
    {
        var os = NovaOs();
        os.IniciarDiagnostico(Usuario, DateTimeOffset.UtcNow);
        os.AdicionarServico(_servico.Id, _servico.Nome, _servico.PrecoMaoDeObra);
        os.AdicionarPeca(_peca.Id, _peca.Nome, quantidadePeca, _peca.Preco);
        os.EnviarOrcamento(Usuario, DateTimeOffset.UtcNow);
        return os;
    }

    [Fact]
    public async Task Abrir_com_veiculo_existente_gera_numero_sequencial()
    {
        _veiculos.ObterPorPlacaAsync(_veiculo.Placa, Arg.Any<CancellationToken>()).Returns(_veiculo);

        var os = await Abrir.ExecutarAsync(
            new AbrirOrdemDeServicoRequest("529.982.247-25", new VeiculoDaOrdemRequest("ABC1D23", null, null, null), "Barulho"),
            Usuario);

        Assert.Matches(@"^OS-\d{4}-000123$", os.Ordem.Numero);
        Assert.Equal(StatusOS.Recebida, os.Ordem.Status);
        Assert.Equal(_veiculo.Id, os.Veiculo.Id);
        _veiculos.DidNotReceive().Adicionar(Arg.Any<Veiculo>());
        _ordens.Received(1).Adicionar(Arg.Any<OrdemDeServico>());
        await _uow.Received(1).SalvarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Abrir_com_placa_nova_cadastra_o_veiculo_na_hora()
    {
        var os = await Abrir.ExecutarAsync(
            new AbrirOrdemDeServicoRequest("52998224725", new VeiculoDaOrdemRequest("XYZ9A87", "Fiat", "Uno", 2015), "Revisão"),
            Usuario);

        Assert.Equal("XYZ9A87", os.Veiculo.Placa.Valor);
        _veiculos.Received(1).Adicionar(Arg.Is<Veiculo>(v => v.ClienteId == _cliente.Id));
    }

    [Fact]
    public async Task Abrir_com_placa_nova_sem_dados_do_veiculo_lanca_dado_invalido()
    {
        await Assert.ThrowsAsync<DadoInvalidoException>(() => Abrir.ExecutarAsync(
            new AbrirOrdemDeServicoRequest("52998224725", new VeiculoDaOrdemRequest("XYZ9A87", null, null, null), "Revisão"),
            Usuario));
    }

    [Fact]
    public async Task Abrir_para_cliente_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => Abrir.ExecutarAsync(
            new AbrirOrdemDeServicoRequest("11.222.333/0001-81", new VeiculoDaOrdemRequest("ABC1D23", null, null, null), "X"),
            Usuario));
    }

    [Fact]
    public async Task Abrir_para_cliente_inativo_lanca_regra_de_negocio()
    {
        _cliente.Inativar();

        await Assert.ThrowsAsync<DomainException>(() => Abrir.ExecutarAsync(
            new AbrirOrdemDeServicoRequest("52998224725", new VeiculoDaOrdemRequest("ABC1D23", null, null, null), "X"),
            Usuario));
    }

    [Fact]
    public async Task Abrir_com_veiculo_de_outro_cliente_lanca_regra_de_negocio()
    {
        var deOutro = new Veiculo(Guid.NewGuid(), Placa.Criar("ABC1D23"), "VW", "Gol", 2020);
        _veiculos.ObterPorPlacaAsync(deOutro.Placa, Arg.Any<CancellationToken>()).Returns(deOutro);

        await Assert.ThrowsAsync<DomainException>(() => Abrir.ExecutarAsync(
            new AbrirOrdemDeServicoRequest("52998224725", new VeiculoDaOrdemRequest("ABC1D23", null, null, null), "X"),
            Usuario));
    }

    [Fact]
    public async Task Incluir_servico_e_peca_atualiza_orcamento()
    {
        var os = NovaOs();

        await AdicionarServico.ExecutarAsync(os.Id, new AdicionarServicoRequest(_servico.Id));
        var orcamento = await AdicionarPeca.ExecutarAsync(os.Id, new AdicionarPecaRequest(_peca.Id, 2));

        Assert.Equal(190m, orcamento.Orcamento.Total.Valor);
        Assert.Equal(2, orcamento.Orcamento.Versao);
        Assert.Single(orcamento.Servicos);
        Assert.Single(orcamento.Pecas);
    }

    [Fact]
    public async Task Incluir_servico_inativo_ou_inexistente_e_rejeitado()
    {
        var os = NovaOs();
        _servico.Inativar();

        await Assert.ThrowsAsync<DomainException>(() => AdicionarServico.ExecutarAsync(os.Id, new AdicionarServicoRequest(_servico.Id)));
        await Assert.ThrowsAsync<NaoEncontradoException>(() => AdicionarServico.ExecutarAsync(os.Id, new AdicionarServicoRequest(Guid.NewGuid())));
    }

    [Fact]
    public async Task Incluir_peca_sem_saldo_considera_o_que_ja_foi_incluido()
    {
        var os = NovaOs();
        await AdicionarPeca.ExecutarAsync(os.Id, new AdicionarPecaRequest(_peca.Id, 4));

        await Assert.ThrowsAsync<DomainException>(() => AdicionarPeca.ExecutarAsync(os.Id, new AdicionarPecaRequest(_peca.Id, 2)));
        Assert.Equal(5, _peca.Saldo);
    }

    [Fact]
    public async Task Incluir_peca_inativa_ou_inexistente_e_rejeitado()
    {
        var os = NovaOs();
        _peca.Inativar();

        await Assert.ThrowsAsync<DomainException>(() => AdicionarPeca.ExecutarAsync(os.Id, new AdicionarPecaRequest(_peca.Id, 1)));
        await Assert.ThrowsAsync<NaoEncontradoException>(() => AdicionarPeca.ExecutarAsync(os.Id, new AdicionarPecaRequest(Guid.NewGuid(), 1)));
    }

    [Fact]
    public async Task Remover_itens_e_consultar_orcamento()
    {
        var os = NovaOs();
        var servico = (await AdicionarServico.ExecutarAsync(os.Id, new AdicionarServicoRequest(_servico.Id))).Servicos.Single();
        var peca = (await AdicionarPeca.ExecutarAsync(os.Id, new AdicionarPecaRequest(_peca.Id, 1))).Pecas.Single();

        await RemoverServico.ExecutarAsync(os.Id, servico.Id);
        await RemoverPeca.ExecutarAsync(os.Id, peca.Id);

        Assert.Equal(0m, (await ObterOrcamento.ExecutarAsync(os.Id)).Orcamento.Total.Valor);
        await Assert.ThrowsAsync<NaoEncontradoException>(() => RemoverServico.ExecutarAsync(os.Id, Guid.NewGuid()));
        await Assert.ThrowsAsync<NaoEncontradoException>(() => RemoverPeca.ExecutarAsync(os.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Diagnostico_e_envio_mudam_status()
    {
        var os = NovaOs();
        os.AdicionarServico(_servico.Id, _servico.Nome, _servico.PrecoMaoDeObra);

        Assert.Equal(StatusOS.EmDiagnostico, (await IniciarDiagnostico.ExecutarAsync(os.Id, Usuario)).Ordem.Status);
        var enviada = await EnviarOrcamento.ExecutarAsync(os.Id, Usuario);

        Assert.Equal(StatusOS.AguardandoAprovacao, enviada.Ordem.Status);
        Assert.Equal(3, enviada.Ordem.Historico.Count);
    }

    [Fact]
    public async Task Aprovar_baixa_estoque_e_inicia_execucao_em_uma_transacao()
    {
        var os = OsAguardandoAprovacao(quantidadePeca: 2);

        var resposta = await AprovarOrcamento.ExecutarAsync(os.Id, _cliente.Id, Usuario);

        Assert.Equal(StatusOS.EmExecucao, resposta.Ordem.Status);
        Assert.Equal(3, _peca.Saldo);
        Assert.Contains(_peca.Movimentacoes, m => m.Tipo == TipoMovimentacao.SaidaOS && m.OrdemDeServicoId == os.Id);
        await _uow.Received(1).SalvarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Aprovar_sem_estoque_suficiente_nao_grava_nada()
    {
        var os = OsAguardandoAprovacao(quantidadePeca: 5);
        _peca.BaixarPorOS(1, Guid.NewGuid(), DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<DomainException>(() => AprovarOrcamento.ExecutarAsync(os.Id, _cliente.Id, Usuario));
        await _uow.DidNotReceive().SalvarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cliente_nao_aprova_nem_recusa_os_de_outro_cliente()
    {
        var os = OsAguardandoAprovacao();
        var outroCliente = Guid.NewGuid();

        await Assert.ThrowsAsync<NaoEncontradoException>(() => AprovarOrcamento.ExecutarAsync(os.Id, outroCliente, Usuario));
        await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            RecusarOrcamento.ExecutarAsync(os.Id, outroCliente, Usuario, new RecusarOrcamentoRequest(null)));
        Assert.Equal(StatusOS.AguardandoAprovacao, os.Status);
    }

    [Fact]
    public async Task Recusar_finaliza_sem_mexer_no_estoque()
    {
        var os = OsAguardandoAprovacao();

        var resposta = await RecusarOrcamento.ExecutarAsync(os.Id, _cliente.Id, Usuario, new RecusarOrcamentoRequest("Caro"));

        Assert.Equal(StatusOS.Finalizada, resposta.Ordem.Status);
        Assert.Equal(ResultadoOS.OrcamentoRecusado, resposta.Ordem.Resultado);
        Assert.Equal(5, _peca.Saldo);
    }

    [Fact]
    public async Task Finalizar_e_entregar()
    {
        var os = OsAguardandoAprovacao();
        await AprovarOrcamento.ExecutarAsync(os.Id, _cliente.Id, Usuario);

        await FinalizarExecucao.ExecutarAsync(os.Id, Usuario);
        Assert.Equal(StatusOS.Finalizada, os.Status);
        Assert.NotNull(os.TempoDeExecucao);

        await RegistrarEntrega.ExecutarAsync(os.Id, Usuario);
        Assert.Equal(StatusOS.Entregue, os.Status);
        Assert.NotNull(os.EntregueEm);
    }

    [Fact]
    public async Task Cliente_consulta_somente_as_proprias_os()
    {
        var os = NovaOs();
        _ordens.ListarPorClienteAsync(_cliente.Id, Arg.Any<CancellationToken>()).Returns([os]);

        Assert.Single(await ListarDoCliente.ExecutarAsync(_cliente.Id));
        Assert.Equal(os.Id, (await ObterDoCliente.ExecutarAsync(os.Id, _cliente.Id)).Ordem.Id);
        await Assert.ThrowsAsync<NaoEncontradoException>(() => ObterDoCliente.ExecutarAsync(os.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Os_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => Obter.ExecutarAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Obter_detalhe_traz_cliente_veiculo_e_historico()
    {
        var os = NovaOs();

        var detalhe = await Obter.ExecutarAsync(os.Id);

        Assert.Equal(_cliente.Id, detalhe.Cliente.Id);
        Assert.Equal("ABC1D23", detalhe.Veiculo.Placa.Valor);
        Assert.Single(detalhe.Ordem.Historico);
    }

    private static AbrirOrdemDeServicoRequest AberturaCompleta(string documento = "52998224725",
        ClienteDaOrdemRequest? cliente = null, AdicionarServicoRequest[]? servicos = null,
        AdicionarPecaRequest[]? pecas = null) =>
        new(documento, new VeiculoDaOrdemRequest("XYZ9A87", "Fiat", "Uno", 2015), "Barulho", cliente, servicos, pecas);

    [Fact]
    public async Task Abrir_com_servicos_e_pecas_ja_monta_o_orcamento_sem_baixar_estoque()
    {
        var os = await Abrir.ExecutarAsync(AberturaCompleta(
            servicos: [new AdicionarServicoRequest(_servico.Id)], pecas: [new AdicionarPecaRequest(_peca.Id, 2)]), Usuario);

        Assert.Equal(StatusOS.Recebida, os.Ordem.Status);
        Assert.Equal(120m + 2 * 35m, os.Ordem.Orcamento.Total.Valor);
        Assert.Equal(5, _peca.Saldo);
        await _uow.Received(1).SalvarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Abrir_com_cliente_novo_cadastra_na_hora()
    {
        var os = await Abrir.ExecutarAsync(AberturaCompleta("11.222.333/0001-81",
            new ClienteDaOrdemRequest("Frota SA", "frota@email.com", "1133334444")), Usuario);

        Assert.Equal("Frota SA", os.Cliente.Nome);
        Assert.Equal(os.Cliente.Id, os.Veiculo.ClienteId);
        _clientes.Received(1).Adicionar(os.Cliente);
    }

    [Fact]
    public async Task Abrir_com_cliente_ja_cadastrado_mantem_o_cadastro_atual()
    {
        var os = await Abrir.ExecutarAsync(AberturaCompleta(cliente: new ClienteDaOrdemRequest("Outro nome", null, null)), Usuario);

        Assert.Equal("Maria", os.Cliente.Nome);
        _clientes.DidNotReceive().Adicionar(Arg.Any<Cliente>());
    }

    [Fact]
    public async Task Abrir_com_item_invalido_nao_grava_nem_notifica()
    {
        AbrirOrdemDeServicoRequest[] invalidas =
        [
            AberturaCompleta(servicos: [new AdicionarServicoRequest(Guid.NewGuid())]),
            AberturaCompleta(pecas: [new AdicionarPecaRequest(Guid.NewGuid(), 1)]),
            AberturaCompleta(pecas: [new AdicionarPecaRequest(_peca.Id, 0)]),
            // A mesma peça em duas linhas: a soma passa do saldo de 5.
            AberturaCompleta(pecas: [new AdicionarPecaRequest(_peca.Id, 3), new AdicionarPecaRequest(_peca.Id, 3)])
        ];

        foreach (var request in invalidas)
            await Assert.ThrowsAnyAsync<Exception>(() => Abrir.ExecutarAsync(request, Usuario));

        await _uow.DidNotReceive().SalvarAsync(Arg.Any<CancellationToken>());
        await _notificador.DidNotReceiveWithAnyArgs().NotificarStatusAsync(null!, null!);
    }

    [Fact]
    public async Task Consultar_status_devolve_a_os()
    {
        var os = NovaOs();

        Assert.Equal(StatusOS.Recebida, (await ConsultarStatus.ExecutarAsync(os.Id)).Status);
        await Assert.ThrowsAsync<NaoEncontradoException>(() => ConsultarStatus.ExecutarAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(DecisaoDoOrcamento.Aprovado, StatusOS.EmExecucao, 3)]
    [InlineData(DecisaoDoOrcamento.Recusado, StatusOS.Finalizada, 5)]
    public async Task Decisao_externa_segue_as_regras_do_cliente(DecisaoDoOrcamento decisao, StatusOS esperado, int saldo)
    {
        var os = OsAguardandoAprovacao(quantidadePeca: 2);

        await DecidirOrcamento.ExecutarAsync(new DecidirOrcamentoRequest(os.Numero, decisao, "Motivo"));

        Assert.Equal(esperado, os.Status);
        Assert.Equal(saldo, _peca.Saldo);
        Assert.Equal(DecidirOrcamento.UsuarioExterno, os.Historico.Last().UsuarioId);
    }

    [Fact]
    public async Task Decisao_externa_sem_decisao_ou_sem_numero_nao_aprova()
    {
        var os = OsAguardandoAprovacao();

        await Assert.ThrowsAsync<DadoInvalidoException>(() =>
            DecidirOrcamento.ExecutarAsync(new DecidirOrcamentoRequest(os.Numero, null, null)));
        await Assert.ThrowsAsync<DadoInvalidoException>(() =>
            DecidirOrcamento.ExecutarAsync(new DecidirOrcamentoRequest(os.Numero, (DecisaoDoOrcamento)9, null)));
        await Assert.ThrowsAsync<DadoInvalidoException>(() =>
            DecidirOrcamento.ExecutarAsync(new DecidirOrcamentoRequest(" ", DecisaoDoOrcamento.Aprovado, null)));
        await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            DecidirOrcamento.ExecutarAsync(new DecidirOrcamentoRequest("OS-2026-999999", DecisaoDoOrcamento.Aprovado, null)));
        Assert.Equal(StatusOS.AguardandoAprovacao, os.Status);
    }

    [Fact]
    public async Task Cliente_e_avisado_depois_de_gravar_na_abertura_e_em_cada_mudanca_de_status()
    {
        var chamadas = new List<string>();
        _uow.When(u => u.SalvarAsync(Arg.Any<CancellationToken>())).Do(_ => chamadas.Add("gravou"));
        _notificador.When(n => n.NotificarStatusAsync(Arg.Any<OrdemDeServico>(), _cliente))
            .Do(c => chamadas.Add(c.Arg<OrdemDeServico>().Status.ToString()));

        var os = (await Abrir.ExecutarAsync(AberturaCompleta(pecas: [new AdicionarPecaRequest(_peca.Id, 1)]), Usuario)).Ordem;
        _ordens.ObterPorIdAsync(os.Id, Arg.Any<CancellationToken>()).Returns(os);
        await IniciarDiagnostico.ExecutarAsync(os.Id, Usuario);
        await EnviarOrcamento.ExecutarAsync(os.Id, Usuario);
        await AprovarOrcamento.ExecutarAsync(os.Id, _cliente.Id, Usuario);
        await FinalizarExecucao.ExecutarAsync(os.Id, Usuario);
        await RegistrarEntrega.ExecutarAsync(os.Id, Usuario);

        var recusada = OsAguardandoAprovacao();
        await RecusarOrcamento.ExecutarAsync(recusada.Id, _cliente.Id, Usuario, new RecusarOrcamentoRequest(null));

        Assert.Equal(
            ["gravou", "Recebida", "gravou", "EmDiagnostico", "gravou", "AguardandoAprovacao", "gravou", "EmExecucao",
                "gravou", "Finalizada", "gravou", "Entregue", "gravou", "Finalizada"], chamadas);
    }
}

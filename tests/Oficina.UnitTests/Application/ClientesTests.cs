using NSubstitute;
using Oficina.Application.Abstracoes;
using Oficina.Application.Clientes;
using Oficina.Application.Comum;
using Oficina.Domain.Clientes;
using Oficina.Domain.Comum;
using Oficina.Domain.Identidade;

namespace Oficina.UnitTests.Application;

public class ClientesTests
{
    private readonly IClienteRepository _clientes = Substitute.For<IClienteRepository>();
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly ISenhaHasher _hasher = Substitute.For<ISenhaHasher>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    public ClientesTests()
    {
        _hasher.Gerar(Arg.Any<string>()).Returns("hash");
    }

    private CriarCliente Criar => new(_clientes, _usuarios, _hasher, _uow);
    private ObterCliente Obter => new(_clientes);
    private ObterClientePorDocumento ObterPorDocumento => new(_clientes);
    private ListarClientes Listar => new(_clientes);
    private AtualizarCliente Atualizar => new(_clientes, _uow);
    private RemoverCliente Remover => new(_clientes, _uow);

    private static Cliente NovoCliente() => new(Documento.Criar("52998224725"), "Maria", null, null);

    [Fact]
    public async Task Criar_com_senha_cria_acesso_do_cliente()
    {
        var resposta = await Criar.ExecutarAsync(new CriarClienteRequest("529.982.247-25", "Maria", null, null, "Senha@123"));

        Assert.Equal("52998224725", resposta.Documento.Numero);
        Assert.Equal(TipoPessoa.Fisica, resposta.Documento.Tipo);
        _clientes.Received(1).Adicionar(Arg.Any<Cliente>());
        _usuarios.Received(1).Adicionar(Arg.Is<Usuario>(u => u.Papel == Papel.Cliente && u.Login == "52998224725"));
        await _uow.Received(1).SalvarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Criar_sem_senha_nao_cria_acesso()
    {
        await Criar.ExecutarAsync(new CriarClienteRequest("52998224725", "Maria", null, null, null));

        _usuarios.DidNotReceive().Adicionar(Arg.Any<Usuario>());
    }

    [Fact]
    public async Task Criar_com_senha_curta_lanca_dado_invalido()
    {
        await Assert.ThrowsAsync<DadoInvalidoException>(() =>
            Criar.ExecutarAsync(new CriarClienteRequest("52998224725", "Maria", null, null, "123")));
        await _uow.DidNotReceive().SalvarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Criar_com_documento_duplicado_lanca_conflito()
    {
        _clientes.ObterPorDocumentoAsync(Arg.Any<Documento>(), Arg.Any<CancellationToken>()).Returns(NovoCliente());

        await Assert.ThrowsAsync<ConflitoException>(() =>
            Criar.ExecutarAsync(new CriarClienteRequest("52998224725", "Maria", null, null, null)));
    }

    [Fact]
    public async Task Obter_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => Obter.ExecutarAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NaoEncontradoException>(() => ObterPorDocumento.ExecutarAsync("52998224725"));
    }

    [Fact]
    public async Task Obter_por_id_e_por_documento()
    {
        var cliente = NovoCliente();
        _clientes.ObterPorIdAsync(cliente.Id, Arg.Any<CancellationToken>()).Returns(cliente);
        _clientes.ObterPorDocumentoAsync(cliente.Documento, Arg.Any<CancellationToken>()).Returns(cliente);

        Assert.Equal(cliente.Id, (await Obter.ExecutarAsync(cliente.Id)).Id);
        Assert.Equal(cliente.Id, (await ObterPorDocumento.ExecutarAsync("529.982.247-25")).Id);
    }

    [Fact]
    public async Task Listar_normaliza_paginacao()
    {
        _clientes.ListarAsync(1, 100, Arg.Any<CancellationToken>()).Returns([NovoCliente()]);

        var lista = await Listar.ExecutarAsync(0, 500);

        Assert.Single(lista);
    }

    [Fact]
    public async Task Atualizar_e_remover_logicamente()
    {
        var cliente = NovoCliente();
        _clientes.ObterPorIdAsync(cliente.Id, Arg.Any<CancellationToken>()).Returns(cliente);

        var atualizado = await Atualizar.ExecutarAsync(cliente.Id, new AtualizarClienteRequest("Maria Souza", "m@x.com", null));
        await Remover.ExecutarAsync(cliente.Id);

        Assert.Equal("Maria Souza", atualizado.Nome);
        Assert.False(cliente.Ativo);
        await _uow.Received(2).SalvarAsync(Arg.Any<CancellationToken>());
    }
}

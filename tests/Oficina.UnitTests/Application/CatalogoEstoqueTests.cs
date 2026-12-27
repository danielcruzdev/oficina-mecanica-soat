using NSubstitute;
using Oficina.Application.Abstracoes;
using Oficina.Application.Catalogo;
using Oficina.Application.Comum;
using Oficina.Application.Estoque;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;

namespace Oficina.UnitTests.Application;

public class CatalogoEstoqueTests
{
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task Servico_crud_completo()
    {
        var repo = Substitute.For<IServicoRepository>();
        var criado = await new CriarServico(repo, _uow).ExecutarAsync(new ServicoRequest("Alinhamento", null, 120m, 45));
        repo.Received(1).Adicionar(Arg.Any<Servico>());

        var servico = new Servico("Alinhamento", null, Dinheiro.Criar(120m), 45);
        repo.ObterPorIdAsync(servico.Id, Arg.Any<CancellationToken>()).Returns(servico);
        repo.ListarAsync(1, 20, Arg.Any<CancellationToken>()).Returns([servico]);

        var atualizado = await new AtualizarServico(repo, _uow).ExecutarAsync(servico.Id, new ServicoRequest("Alinhamento 3D", "x", 150m, 50));
        await new RemoverServico(repo, _uow).ExecutarAsync(servico.Id);

        Assert.Equal(120m, criado.PrecoMaoDeObra.Valor);
        Assert.Equal("Alinhamento 3D", atualizado.Nome);
        Assert.False((await new ObterServico(repo).ExecutarAsync(servico.Id)).Ativo);
        Assert.Single(await new ListarServicos(repo).ExecutarAsync(null, null));
        await Assert.ThrowsAsync<NaoEncontradoException>(() => new ObterServico(repo).ExecutarAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Servico_com_preco_negativo_lanca_dado_invalido()
    {
        await Assert.ThrowsAsync<DadoInvalidoException>(() => new CriarServico(Substitute.For<IServicoRepository>(), _uow)
            .ExecutarAsync(new ServicoRequest("X", null, -1m, 10)));
    }

    [Fact]
    public async Task Peca_crud_e_entrada_de_estoque()
    {
        var repo = Substitute.For<IPecaRepository>();

        var criada = await new CriarPeca(repo, _uow, TimeProvider.System).ExecutarAsync(new CriarPecaRequest("flt-1", "Filtro", TipoItem.Peca, "un", 35m, 2, 10));
        repo.Received(1).Adicionar(Arg.Any<Peca>());

        var peca = new Peca("FLT-1", "Filtro", TipoItem.Peca, "un", Dinheiro.Criar(35m), 2, 10, DateTimeOffset.UtcNow);
        repo.ObterPorIdAsync(peca.Id, Arg.Any<CancellationToken>()).Returns(peca);
        repo.ListarAsync(1, 20, Arg.Any<CancellationToken>()).Returns([peca]);

        var comEntrada = await new RegistrarEntradaDeEstoque(repo, _uow, TimeProvider.System).ExecutarAsync(peca.Id, new EntradaEstoqueRequest(5));
        var atualizada = await new AtualizarPeca(repo, _uow).ExecutarAsync(peca.Id, new AtualizarPecaRequest("Filtro X", TipoItem.Peca, "un", 40m, 3));
        await new RemoverPeca(repo, _uow).ExecutarAsync(peca.Id);

        Assert.Equal("FLT-1", criada.Sku);
        Assert.Equal(15, comEntrada.Saldo);
        Assert.Equal(40m, atualizada.Preco.Valor);
        Assert.False((await new ObterPeca(repo).ExecutarAsync(peca.Id)).Ativo);
        Assert.Single(await new ListarPecas(repo).ExecutarAsync(null, null));
        await Assert.ThrowsAsync<NaoEncontradoException>(() => new ObterPeca(repo).ExecutarAsync(Guid.NewGuid()));
    }
}

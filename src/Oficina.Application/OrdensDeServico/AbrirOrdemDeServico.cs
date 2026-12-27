using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Catalogo;
using Oficina.Domain.Clientes;
using Oficina.Domain.Comum;
using Oficina.Domain.Estoque;
using Oficina.Domain.OrdensDeServico;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.OrdensDeServico;

/// <summary>Se a placa ainda não existir, marca, modelo e ano são usados para cadastrar o veículo na hora.</summary>
public sealed record VeiculoDaOrdemRequest(string Placa, string? Marca, string? Modelo, int? Ano);

/// <summary>Usado só para cadastrar o cliente na hora. Se o CPF/CNPJ já existir, o cadastro atual é mantido.</summary>
public sealed record ClienteDaOrdemRequest(string Nome, string? Email, string? Telefone);

public sealed record AbrirOrdemDeServicoRequest(
    string DocumentoCliente,
    VeiculoDaOrdemRequest Veiculo,
    string DescricaoProblema,
    ClienteDaOrdemRequest? Cliente = null,
    IReadOnlyList<AdicionarServicoRequest>? Servicos = null,
    IReadOnlyList<AdicionarPecaRequest>? Pecas = null);

/// <summary>Tudo ou nada: cliente, veículo, OS e itens são gravados juntos, no único SalvarAsync.</summary>
public sealed class AbrirOrdemDeServico(
    IOrdemDeServicoRepository ordens,
    IClienteRepository clientes,
    IVeiculoRepository veiculos,
    IServicoRepository servicos,
    IPecaRepository pecas,
    IUnitOfWork unitOfWork,
    INotificadorDeCliente notificador,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(AbrirOrdemDeServicoRequest request, Guid usuarioId,
        CancellationToken ct = default)
    {
        var cliente = await ObterOuCadastrarCliente(request, ct);
        var veiculo = await ObterOuCadastrarVeiculo(request.Veiculo, cliente, ct);

        var agora = relogio.GetUtcNow();
        var numero = $"OS-{agora.Year}-{await ordens.ProximoSequencialAsync(ct):D6}";
        var ordem = OrdemDeServico.Abrir(numero, cliente.Id, veiculo.Id, request.DescricaoProblema, usuarioId, agora);
        foreach (var servico in request.Servicos ?? [])
            await ordem.IncluirServicoAsync(servicos, servico, ct);
        foreach (var peca in request.Pecas ?? [])
            await ordem.IncluirPecaAsync(pecas, peca, ct);
        ordens.Adicionar(ordem);

        await unitOfWork.SalvarAsync(ct);
        await notificador.NotificarStatusAsync(ordem, cliente);
        return new OrdemDeServicoDetalhada(ordem, cliente, veiculo);
    }

    private async Task<Cliente> ObterOuCadastrarCliente(AbrirOrdemDeServicoRequest request, CancellationToken ct)
    {
        var documento = Documento.Criar(request.DocumentoCliente);
        var cliente = await clientes.ObterPorDocumentoAsync(documento, ct);
        if (cliente is null)
        {
            var dados = request.Cliente
                ?? throw new NaoEncontradoException("Cliente não encontrado para o CPF/CNPJ informado.");
            cliente = new Cliente(documento, dados.Nome, dados.Email, dados.Telefone);
            clientes.Adicionar(cliente);
            return cliente;
        }

        return cliente.Ativo ? cliente : throw new DomainException("Cliente inativo.");
    }

    private async Task<Veiculo> ObterOuCadastrarVeiculo(VeiculoDaOrdemRequest? dados, Cliente cliente,
        CancellationToken ct)
    {
        var placa = Placa.Criar(dados?.Placa);
        var veiculo = await veiculos.ObterPorPlacaAsync(placa, ct);
        if (veiculo is null)
        {
            veiculo = new Veiculo(cliente.Id, placa, dados!.Marca ?? "", dados.Modelo ?? "", dados.Ano ?? 0);
            veiculos.Adicionar(veiculo);
            return veiculo;
        }

        return veiculo.ClienteId == cliente.Id
            ? veiculo
            : throw new DomainException("O veículo informado pertence a outro cliente.");
    }
}

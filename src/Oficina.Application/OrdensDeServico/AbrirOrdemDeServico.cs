using Oficina.Application.Abstracoes;
using Oficina.Application.Comum;
using Oficina.Domain.Clientes;
using Oficina.Domain.Comum;
using Oficina.Domain.OrdensDeServico;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.OrdensDeServico;

/// <summary>Se a placa ainda não existir, marca, modelo e ano são usados para cadastrar o veículo na hora.</summary>
public sealed record VeiculoDaOrdemRequest(string Placa, string? Marca, string? Modelo, int? Ano);

public sealed record AbrirOrdemDeServicoRequest(string DocumentoCliente, VeiculoDaOrdemRequest Veiculo,
    string DescricaoProblema);

public sealed class AbrirOrdemDeServico(
    IOrdemDeServicoRepository ordens,
    IClienteRepository clientes,
    IVeiculoRepository veiculos,
    IUnitOfWork unitOfWork,
    TimeProvider relogio)
{
    public async Task<OrdemDeServicoDetalhada> ExecutarAsync(AbrirOrdemDeServicoRequest request, Guid usuarioId,
        CancellationToken ct = default)
    {
        var cliente = await ObterClienteAtivo(request.DocumentoCliente, ct);
        var veiculo = await ObterOuCadastrarVeiculo(request.Veiculo, cliente, ct);

        var agora = relogio.GetUtcNow();
        var numero = $"OS-{agora.Year}-{await ordens.ProximoSequencialAsync(ct):D6}";
        var ordem = OrdemDeServico.Abrir(numero, cliente.Id, veiculo.Id, request.DescricaoProblema, usuarioId, agora);
        ordens.Adicionar(ordem);

        await unitOfWork.SalvarAsync(ct);
        return new OrdemDeServicoDetalhada(ordem, cliente, veiculo);
    }

    private async Task<Cliente> ObterClienteAtivo(string documento, CancellationToken ct)
    {
        var cliente = await clientes.ObterPorDocumentoAsync(Documento.Criar(documento), ct)
            ?? throw new NaoEncontradoException("Cliente não encontrado para o CPF/CNPJ informado.");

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

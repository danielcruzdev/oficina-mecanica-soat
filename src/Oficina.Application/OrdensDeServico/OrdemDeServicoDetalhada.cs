using Oficina.Domain.Clientes;
using Oficina.Domain.OrdensDeServico;
using Oficina.Domain.Veiculos;

namespace Oficina.Application.OrdensDeServico;

/// <summary>Saída dos casos de uso que devolvem a OS completa, com o cliente e o veículo.</summary>
public sealed record OrdemDeServicoDetalhada(OrdemDeServico Ordem, Cliente Cliente, Veiculo Veiculo);

/// <summary>Junta à OS o cliente e o veículo, que são outros agregados.</summary>
public sealed class DetalhamentoDaOrdem(IClienteRepository clientes, IVeiculoRepository veiculos)
{
    public async Task<OrdemDeServicoDetalhada> DetalharAsync(OrdemDeServico ordem, CancellationToken ct)
    {
        var cliente = await clientes.ObterPorIdAsync(ordem.ClienteId, ct);
        var veiculo = await veiculos.ObterPorIdAsync(ordem.VeiculoId, ct);
        return new OrdemDeServicoDetalhada(ordem, cliente!, veiculo!);
    }
}

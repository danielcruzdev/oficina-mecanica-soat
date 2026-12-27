using Oficina.Domain.Clientes;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Application.Abstracoes;

/// <summary>
/// Avisa o cliente do status atual da OS, sempre depois de gravar. Uma falha no envio não desfaz a mudança
/// de status: a implementação registra o erro e não lança exceção.
/// </summary>
public interface INotificadorDeCliente
{
    Task NotificarStatusAsync(OrdemDeServico ordem, Cliente cliente);
}

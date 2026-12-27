using Oficina.Domain.Clientes;

namespace Oficina.Api.Presenters;

public sealed record ClienteResponse(Guid Id, string Documento, TipoPessoa TipoPessoa, string Nome, string? Email,
    string? Telefone, bool Ativo);

public static class ClientePresenter
{
    public static ClienteResponse Apresentar(Cliente c) =>
        new(c.Id, c.Documento.Numero, c.Documento.Tipo, c.Nome, c.Email, c.Telefone, c.Ativo);

    public static IReadOnlyList<ClienteResponse> Apresentar(IEnumerable<Cliente> clientes) =>
        clientes.Select(Apresentar).ToList();
}

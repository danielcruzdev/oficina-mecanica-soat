using System.Globalization;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Oficina.Application.Abstracoes;
using Oficina.Domain.Clientes;
using Oficina.Domain.OrdensDeServico;

namespace Oficina.Infrastructure.Notificacoes;

public sealed class SmtpOptions
{
    public const string Secao = "Smtp";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string Remetente { get; set; } = "oficina@oficina.local";
}

internal sealed class NotificadorPorEmail(IOptions<SmtpOptions> options, ILogger<NotificadorPorEmail> logger)
    : INotificadorDeCliente
{
    private static readonly TimeSpan TempoLimite = TimeSpan.FromSeconds(5);

    // Formato explícito para não depender das culturas instaladas na imagem Docker.
    private static readonly NumberFormatInfo Reais = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };

    public async Task NotificarStatusAsync(OrdemDeServico ordem, Cliente cliente)
    {
        if (cliente.Email is null)
            return;

        try
        {
            var smtp = options.Value;
            using var mensagem = new MailMessage(smtp.Remetente, cliente.Email,
                $"{ordem.Numero}: {Descrever(ordem.Status)}", Corpo(ordem, cliente));
            using var client = new SmtpClient(smtp.Host, smtp.Port);
            using var limite = new CancellationTokenSource(TempoLimite);
            await client.SendMailAsync(mensagem, limite.Token);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao enviar o e-mail de status da {Numero} ({Status})", ordem.Numero, ordem.Status);
        }
    }

    private static string Corpo(OrdemDeServico ordem, Cliente cliente)
    {
        var corpo = $"Olá, {cliente.Nome}!\n\nO status da ordem de serviço {ordem.Numero} agora é: {Descrever(ordem.Status)}.\n";
        return ordem.Status == StatusOS.AguardandoAprovacao
            ? corpo + $"Valor do orçamento: R$ {ordem.Orcamento.Total.Valor.ToString("N2", Reais)}.\n"
            : corpo;
    }

    private static string Descrever(StatusOS status) => status switch
    {
        StatusOS.Recebida => "Recebida",
        StatusOS.EmDiagnostico => "Em diagnóstico",
        StatusOS.AguardandoAprovacao => "Aguardando aprovação",
        StatusOS.EmExecucao => "Em execução",
        StatusOS.Finalizada => "Finalizada",
        StatusOS.Entregue => "Entregue",
        _ => status.ToString()
    };
}

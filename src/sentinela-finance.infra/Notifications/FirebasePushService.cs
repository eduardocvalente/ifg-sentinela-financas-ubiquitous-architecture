using FirebaseAdmin.Messaging;
using Microsoft.Extensions.Logging;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Ports.Driven;

namespace Sentinela.Finance.Infra.Notifications;

public sealed class FirebasePushService : IPushNotificationService
{
    private readonly ILogger<FirebasePushService> _logger;

    public FirebasePushService(ILogger<FirebasePushService> logger) => _logger = logger;

    public async Task EnviarAsync(SituacaoFinanceira situacao, string deviceToken, CancellationToken ct)
    {
        try
        {
            var message = new Message
            {
                Token = deviceToken,
                Notification = new Notification
                {
                    Title = $"Sentinela Finance — {situacao.Nivel}",
                    Body  = situacao.Mensagem
                },
                Data = new Dictionary<string, string>
                {
                    ["cnpj"]    = situacao.Cnpj,
                    ["nivel"]   = situacao.Nivel.ToString(),
                    ["momento"] = situacao.Momento.ToString("o")
                }
            };

            var response = await FirebaseMessaging.DefaultInstance.SendAsync(message, ct);
            _logger.LogDebug("FCM enviado: {MessageId}", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar push FCM para CNPJ {Cnpj}", situacao.Cnpj);
        }
    }
}

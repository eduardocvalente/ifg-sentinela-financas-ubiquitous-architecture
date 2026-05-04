using Microsoft.Extensions.Logging;
using MQTTnet;
using MQTTnet.Client;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Ports.Driven;
using System.Text;
using System.Text.Json;

namespace Sentinela.Finance.Infra.Messaging;

public sealed class MqttAlertaPublisher : IAlertaPublisher, IAsyncDisposable
{
    private readonly IMqttClient _client;
    private readonly ILogger<MqttAlertaPublisher> _logger;
    private readonly MqttClientOptions _options;

    public MqttAlertaPublisher(MqttClientOptions options, ILogger<MqttAlertaPublisher> logger)
    {
        _logger  = logger;
        _options = options;
        _client  = new MqttFactory().CreateMqttClient();
    }

    public async Task PublicarAsync(SituacaoFinanceira situacao, CancellationToken ct)
    {
        try
        {
            if (!_client.IsConnected)
                await _client.ConnectAsync(_options, ct);

            var topico  = $"financeiro/alerta/{situacao.Cnpj}";
            var payload = JsonSerializer.Serialize(new
            {
                situacao.Cnpj,
                Nivel    = situacao.Nivel.ToString(),
                situacao.Mensagem,
                Momento  = situacao.Momento.ToString("o")
            });

            var message = new MqttApplicationMessageBuilder()
                .WithTopic(topico)
                .WithPayload(Encoding.UTF8.GetBytes(payload))
                .WithRetainFlag()
                .Build();

            await _client.PublishAsync(message, ct);

            _logger.LogDebug("MQTT publicado em {Topico}: {Nivel}", topico, situacao.Nivel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao publicar alerta MQTT para CNPJ {Cnpj}", situacao.Cnpj);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client.IsConnected)
            await _client.DisconnectAsync();
        _client.Dispose();
    }
}

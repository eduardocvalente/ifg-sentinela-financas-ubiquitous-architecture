using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MQTTnet;
using MQTTnet.Client;
using Sentinela.Finance.Domain.Ports.Driven;
using Sentinela.Finance.Infra.Importers;
using Sentinela.Finance.Infra.Messaging;
using Sentinela.Finance.Infra.Notifications;
using Sentinela.Finance.Infra.Persistence;
using Sentinela.Finance.Infra.Persistence.Repositories;

namespace Sentinela.Finance.Infra;

public static class InfraServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connStr = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionString 'Default' não configurada.");

        services.AddDbContext<FinanceiroDbContext>(opt =>
            opt.UseNpgsql(connStr, npgsql =>
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null)));

        services.AddScoped<IFinanceiroRepository, FinanceiroRepository>();

        var mqttHost = configuration["Mqtt:Host"] ?? "localhost";
        var mqttPort = int.TryParse(configuration["Mqtt:Port"], out var p) ? p : 1883;

        var mqttOptions = new MqttClientOptionsBuilder()
            .WithTcpServer(mqttHost, mqttPort)
            .WithClientId($"sentinela-finance-{Environment.MachineName}")
            .Build();

        services.AddSingleton(mqttOptions);
        services.AddSingleton<IAlertaPublisher, MqttAlertaPublisher>();
        services.AddSingleton<IPushNotificationService, FirebasePushService>();
        services.AddTransient<OFXImporter>();

        return services;
    }
}

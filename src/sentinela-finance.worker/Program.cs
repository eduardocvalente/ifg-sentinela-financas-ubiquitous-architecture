using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.WindowsServices;
using Sentinela.Finance.Application;
using Sentinela.Finance.Infra;
using Sentinela.Finance.Infra.Persistence;
using Sentinela.Finance.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

// Detecta se esta rodando como Windows Service e configura adequadamente
if (WindowsServiceHelpers.IsWindowsService())
{
    builder.Services.AddWindowsService(opt => opt.ServiceName = "SentinelaFinance.Worker");
    builder.Logging.AddEventLog(opt => opt.SourceName = "SentinelaFinance");
}

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddHostedService<MonitorFinanceiroWorker>()
    .AddHostedService<OutboxPublisherWorker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
    await db.Database.MigrateAsync();
}

// Modo instalacao: aplica migrations e encerra sem iniciar workers
if (args.Contains("--migrate-only"))
    return;

await host.RunAsync();

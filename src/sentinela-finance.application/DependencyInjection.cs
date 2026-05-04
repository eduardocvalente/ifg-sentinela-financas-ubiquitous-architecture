using Microsoft.Extensions.DependencyInjection;
using Sentinela.Finance.Application.Services;
using Sentinela.Finance.Application.Services.Regras;
using Sentinela.Finance.Application.UseCases;
using Sentinela.Finance.Domain.Ports.Driving;

namespace Sentinela.Finance.Application;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddTransient<IRegraContexto, RegraSaldoInsuficiente>();
        services.AddTransient<IRegraContexto, RegraPagamentoVencendo>();
        services.AddTransient<IRegraContexto, RegraEntradaRelevante>();

        services.AddSingleton<MotorRegraContexto>();
        services.AddTransient<IMonitorFinanceiroUseCase, MonitorFinanceiroUseCase>();

        return services;
    }
}

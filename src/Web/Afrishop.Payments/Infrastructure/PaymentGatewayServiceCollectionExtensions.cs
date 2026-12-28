using Afrishop.Payments.Gateways;
using Afrishop.Payments.Services;
using Afrishop.Payments.Tasks;
using Grand.Business.Core.Interfaces.Checkout.Payments;
using Grand.Business.Core.Interfaces.System.ScheduleTasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Afrishop.Payments.Infrastructure;

public static class PaymentGatewayServiceCollectionExtensions
{
    /// <summary>
    ///     Registers a gateway plugin: its adapter, its GrandNode payment method, and (once) the shared payment
    ///     service and the reconciliation task. Call it from the plugin's StartupApplication.ConfigureServices:
    ///     <code>services.AddPaymentGateway&lt;LencoGateway, LencoPaymentProvider&gt;();</code>
    /// </summary>
    public static IServiceCollection AddPaymentGateway<TGateway, TProvider>(this IServiceCollection services)
        where TGateway : class, IPaymentGateway
        where TProvider : class, IPaymentProvider
    {
        services.AddScoped<TGateway>();
        services.AddScoped<IPaymentGateway>(sp => sp.GetRequiredService<TGateway>());
        services.AddScoped<IPaymentProvider, TProvider>();

        services.TryAddScoped<IGatewayPaymentService, GatewayPaymentService>();
        if (services.All(d => d.ServiceType != typeof(IGatewayHttpClient)))
        {
            services.AddHttpClient(GatewayHttpClient.Name, client => client.Timeout = TimeSpan.FromSeconds(20));
            services.AddSingleton<IGatewayHttpClient, GatewayHttpClient>();
        }
        if (services.All(d => !Equals(d.ServiceKey, GatewayPaymentReconcileTask.TaskName)))
            services.AddKeyedScoped<IScheduleTask, GatewayPaymentReconcileTask>(GatewayPaymentReconcileTask.TaskName);

        return services;
    }
}

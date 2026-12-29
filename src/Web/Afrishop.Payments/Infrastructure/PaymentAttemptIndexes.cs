using Afrishop.Payments.Domain;
using Grand.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Afrishop.Payments.Infrastructure;

/// <summary>
///     The indexes behind the webhook lookup by reference, the order's latest attempt and the reconcile task.
///     Created at startup: payments ship outside the installer, and creating an existing index does nothing.
/// </summary>
public sealed class PaymentAttemptIndexes(IServiceProvider serviceProvider, ILogger<PaymentAttemptIndexes> logger)
    : IHostedService
{
    public static async Task Create(IDatabaseContext databaseContext, IRepository<GatewayPaymentAttempt> repository)
    {
        await databaseContext.CreateIndex(repository,
            OrderBuilder<GatewayPaymentAttempt>.Create().Ascending(x => x.Reference), "Reference", unique: true);
        await databaseContext.CreateIndex(repository,
            OrderBuilder<GatewayPaymentAttempt>.Create().Ascending(x => x.OrderGuid).Descending(x => x.CreatedOnUtc),
            "OrderGuid_CreatedOnUtc");
        await databaseContext.CreateIndex(repository,
            OrderBuilder<GatewayPaymentAttempt>.Create().Ascending(x => x.Status).Ascending(x => x.CreatedOnUtc),
            "Status_CreatedOnUtc");
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!DataSettingsManager.DatabaseIsInstalled()) return;

        try
        {
            using var scope = serviceProvider.CreateScope();
            await Create(scope.ServiceProvider.GetRequiredService<IDatabaseContext>(),
                scope.ServiceProvider.GetRequiredService<IRepository<GatewayPaymentAttempt>>());
        }
        catch (Exception e)
        {
            logger.LogError(e, "Payment attempt indexes could not be created");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

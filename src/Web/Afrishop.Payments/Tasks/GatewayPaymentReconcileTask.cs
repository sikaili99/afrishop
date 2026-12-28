using Afrishop.Payments.Services;
using Grand.Business.Core.Interfaces.System.ScheduleTasks;
using Grand.Data;
using Grand.Domain.Tasks;
using Microsoft.Extensions.Logging;

namespace Afrishop.Payments.Tasks;

/// <summary>
///     Re-checks unfinished gateway payments with their provider, so an order still gets marked paid when the
///     webhook never arrives or the buyer closes the page while approving on their phone.
/// </summary>
public class GatewayPaymentReconcileTask(IGatewayPaymentService payments, ILogger<GatewayPaymentReconcileTask> logger)
    : IScheduleTask
{
    public const string TaskName = "Reconcile gateway payments";

    /// <summary>
    ///     Minutes between runs.
    /// </summary>
    public const int IntervalMinutes = 2;

    public async Task Execute(CancellationToken cancellationToken)
    {
        var checkedCount = await payments.Reconcile(cancellationToken);
        if (checkedCount > 0)
            logger.LogInformation("Reconciled {Count} unfinished gateway payment(s)", checkedCount);
    }

    /// <summary>
    ///     Adds the task to the schedule if it is not there yet. A gateway plugin calls it from Install(); the task
    ///     starts running after the next restart, like every scheduled task.
    /// </summary>
    public static async Task EnsureScheduled(IRepository<ScheduleTask> tasks)
    {
        if (await tasks.GetOneAsync(t => t.ScheduleTaskName == TaskName) != null)
            return;

        await tasks.InsertAsync(new ScheduleTask {
            ScheduleTaskName = TaskName,
            Enabled = true,
            StopOnError = false,
            TimeInterval = IntervalMinutes
        });
    }
}
